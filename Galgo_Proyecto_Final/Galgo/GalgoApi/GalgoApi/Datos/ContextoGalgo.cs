using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using GalgoApi.Modelos;

namespace GalgoApi.Datos;

public partial class ContextoGalgo : DbContext
{
    public ContextoGalgo(DbContextOptions<ContextoGalgo> options)
        : base(options)
    {
    }

    public virtual DbSet<Abono> Abonos { get; set; }

    public virtual DbSet<Cita> Citas { get; set; }

    public virtual DbSet<CitaServicio> CitaServicios { get; set; }

    public virtual DbSet<Factura> Facturas { get; set; }

    public virtual DbSet<FacturaItem> FacturaItems { get; set; }

    public virtual DbSet<Usuario> Usuarios { get; set; }

    public virtual DbSet<Vehiculo> Vehiculos { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasIndex(e => e.Correo, "UQ_Usuarios_Correo").IsUnique();

            // Un teléfono no puede pertenecer a dos cuentas. Filtrado porque el maestro no tiene teléfono (NULL).
            entity.HasIndex(e => e.Telefono, "UX_Usuarios_Telefono")
                .IsUnique()
                .HasFilter("([Telefono] IS NOT NULL)");

            entity.Property(e => e.Apellido).HasMaxLength(60);
            entity.Property(e => e.ClaveHash).HasMaxLength(100);
            entity.Property(e => e.CreadoEn)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Correo).HasMaxLength(150);
            entity.Property(e => e.Nombre).HasMaxLength(60);
            entity.Property(e => e.Rol).HasMaxLength(10);
            entity.Property(e => e.Telefono).HasMaxLength(20);
        });

        modelBuilder.Entity<Vehiculo>(entity =>
        {
            // Una placa identifica a un solo vehículo y pertenece a un solo cliente.
            entity.HasIndex(e => e.Placa, "UQ_Vehiculos_Placa").IsUnique();

            entity.HasIndex(e => e.ClienteId, "IX_Vehiculos_ClienteId");

            entity.Property(e => e.Color).HasMaxLength(30);
            entity.Property(e => e.CreadoEn)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Marca).HasMaxLength(40);
            entity.Property(e => e.Placa).HasMaxLength(12);

            entity.HasOne(d => d.Cliente).WithMany(p => p.Vehiculos)
                .HasForeignKey(d => d.ClienteId)
                .HasConstraintName("FK_Vehiculos_Usuarios");
        });

        modelBuilder.Entity<Cita>(entity =>
        {
            entity.HasIndex(e => e.VehiculoId, "IX_Citas_VehiculoId");

            entity.HasIndex(e => e.Fecha, "IX_Citas_Fecha");

            entity.HasIndex(e => new { e.Fecha, e.Hora }, "UX_Citas_FechaHora_Activas")
                .IsUnique()
                .HasFilter("([Estado]<>N'Cancelada')");

            // Columna calculada en SQL Server (GAL-0001...): EF solo la lee.
            entity.Property(e => e.Codigo)
                .HasMaxLength(14)
                .HasComputedColumnSql("(N'GAL-'+case when [Id]<(10000) then right(N'0000'+CONVERT([nvarchar](10),[Id]),(4)) else CONVERT([nvarchar](10),[Id]) end)", true);
            entity.Property(e => e.CreadaEn)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Descripcion).HasMaxLength(500);
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Pendiente");
            entity.Property(e => e.Hora).HasPrecision(0);
            entity.Property(e => e.Nota)
                .HasMaxLength(300)
                .HasDefaultValue("");
            entity.Property(e => e.Tipo).HasMaxLength(12);

            entity.HasOne(d => d.Vehiculo).WithMany(p => p.Citas)
                .HasForeignKey(d => d.VehiculoId)
                .HasConstraintName("FK_Citas_Vehiculos");
        });

        modelBuilder.Entity<Abono>(entity =>
        {
            entity.HasIndex(e => e.CitaId, "IX_Abonos_CitaId");

            entity.Property(e => e.Articulo).HasMaxLength(200);
            entity.Property(e => e.Estado)
                .HasMaxLength(12)
                .HasDefaultValue("Solicitado");
            entity.Property(e => e.Monto).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.PrecioUnitario).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.RecibidoEn).HasPrecision(0);
            entity.Property(e => e.SolicitadoEn)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.Cita).WithMany(p => p.Abonos)
                .HasForeignKey(d => d.CitaId)
                .HasConstraintName("FK_Abonos_Citas");
        });

        modelBuilder.Entity<CitaServicio>(entity =>
        {
            entity.HasIndex(e => new { e.CitaId, e.Servicio }, "UQ_CitaServicios_CitaServicio").IsUnique();

            entity.Property(e => e.Servicio).HasMaxLength(100);

            entity.HasOne(d => d.Cita).WithMany(p => p.CitaServicios)
                .HasForeignKey(d => d.CitaId)
                .HasConstraintName("FK_CitaServicios_Citas");
        });

        modelBuilder.Entity<Factura>(entity =>
        {
            entity.HasIndex(e => e.CitaId, "UQ_Facturas_Cita").IsUnique();

            entity.Property(e => e.EnviadaFecha).HasPrecision(0);
            entity.Property(e => e.EnvioSolicitado).HasPrecision(0);
            entity.Property(e => e.Itbms).HasColumnType("decimal(12, 2)");
            // Columna calculada en SQL Server (FAC-0001...): EF solo la lee.
            entity.Property(e => e.Numero)
                .HasMaxLength(14)
                .HasComputedColumnSql("(N'FAC-'+case when [Id]<(10000) then right(N'0000'+CONVERT([nvarchar](10),[Id]),(4)) else CONVERT([nvarchar](10),[Id]) end)", true);
            entity.Property(e => e.Subtotal).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Total).HasColumnType("decimal(12, 2)");

            entity.HasOne(d => d.Cita).WithOne(p => p.Factura)
                .HasForeignKey<Factura>(d => d.CitaId)
                .HasConstraintName("FK_Facturas_Citas");
        });

        modelBuilder.Entity<FacturaItem>(entity =>
        {
            entity.HasIndex(e => e.FacturaId, "IX_FacturaItems_FacturaId");

            entity.Property(e => e.Descripcion).HasMaxLength(200);
            entity.Property(e => e.Precio).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Factura).WithMany(p => p.FacturaItems)
                .HasForeignKey(d => d.FacturaId)
                .HasConstraintName("FK_FacturaItems_Facturas");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
