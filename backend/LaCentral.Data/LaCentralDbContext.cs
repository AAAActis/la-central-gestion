using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace LaCentral.Data.Models;

public partial class LaCentralDbContext : DbContext
{
    public LaCentralDbContext(DbContextOptions<LaCentralDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Articulo> Articulo { get; set; }

    public virtual DbSet<ArticuloCodigoAlternativo> ArticuloCodigoAlternativo { get; set; }

    public virtual DbSet<ArticuloHistorialBaja> ArticuloHistorialBaja { get; set; }

    public virtual DbSet<ArticuloHistorialCompra> ArticuloHistorialCompra { get; set; }

    public virtual DbSet<ArticuloPrecioModalidad> ArticuloPrecioModalidad { get; set; }

    public virtual DbSet<Cliente> Cliente { get; set; }

    public virtual DbSet<ClienteDireccion> ClienteDireccion { get; set; }

    public virtual DbSet<ClienteHistorialBaja> ClienteHistorialBaja { get; set; }

    public virtual DbSet<ClienteTelefono> ClienteTelefono { get; set; }

    public virtual DbSet<FacturaCompra> FacturaCompra { get; set; }

    public virtual DbSet<FacturaCompraDetalle> FacturaCompraDetalle { get; set; }

    public virtual DbSet<FacturaVenta> FacturaVenta { get; set; }

    public virtual DbSet<FacturaVentaDetalle> FacturaVentaDetalle { get; set; }

    public virtual DbSet<NotaCreditoCompra> NotaCreditoCompra { get; set; }

    public virtual DbSet<NotaCreditoCompraDetalle> NotaCreditoCompraDetalle { get; set; }

    public virtual DbSet<NotaCreditoCompraFactura> NotaCreditoCompraFactura { get; set; }

    public virtual DbSet<PrecioProveedor> PrecioProveedor { get; set; }

    public virtual DbSet<Proveedor> Proveedor { get; set; }

    public virtual DbSet<ProveedorArticulo> ProveedorArticulo { get; set; }

    public virtual DbSet<ProveedorArticuloHistorial> ProveedorArticuloHistorial { get; set; }

    public virtual DbSet<ProveedorCredencial> ProveedorCredencial { get; set; }

    public virtual DbSet<ProveedorDireccion> ProveedorDireccion { get; set; }

    public virtual DbSet<ProveedorHistorialBaja> ProveedorHistorialBaja { get; set; }

    public virtual DbSet<ProveedorTelefono> ProveedorTelefono { get; set; }

    public virtual DbSet<Provincia> Provincia { get; set; }

    public virtual DbSet<Rol> Rol { get; set; }

    public virtual DbSet<ScrapeCorrida> ScrapeCorrida { get; set; }

    public virtual DbSet<Stock> Stock { get; set; }

    public virtual DbSet<Sucursal> Sucursal { get; set; }

    public virtual DbSet<Transferencia> Transferencia { get; set; }

    public virtual DbSet<TransferenciaDetalle> TransferenciaDetalle { get; set; }

    public virtual DbSet<Usuario> Usuario { get; set; }

    public virtual DbSet<UsuarioHistorialBaja> UsuarioHistorialBaja { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");

        modelBuilder.Entity<Articulo>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("articulo_pkey");

            entity.ToTable("articulo");

            entity.HasIndex(e => e.CodigoBarras, "articulo_codigo_barras_unico")
                .IsUnique()
                .HasFilter("(codigo_barras IS NOT NULL)");

            entity.HasIndex(e => e.CodigoInterno, "articulo_codigo_interno_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "ix_articulo_nombre").UseCollation(new[] { "es-AR-x-icu" });

            entity.HasIndex(e => e.Nombre, "ix_articulo_nombre_trgm")
                .HasMethod("gin")
                .HasOperators(new[] { "gin_trgm_ops" })
                .UseCollation(new[] { "es-AR-x-icu" });

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.AlicuotaIva)
                .HasPrecision(5, 2)
                .HasComment("Alícuota de IVA por defecto del artículo, en porcentaje (21.00, 10.50, …). Se propone en cada línea de compra (058 CA-002/CA-003, D-S7-02). NULL = sin dato, se lee como 21 %. 0 = exento.")
                .HasColumnName("alicuota_iva");
            entity.Property(e => e.CodigoBarras)
                .HasMaxLength(20)
                .HasComment("EAN/UPC del fabricante. Identificador común de equivalencia entre proveedores: dos proveedores que venden la misma pieza traen el mismo código de barras, así que la equivalencia se deduce sin declararla. No reemplaza a articulo_codigo_alternativo (hay repuestos sin EAN, y marcas distintas tienen EAN distinto). VARCHAR y no numérico: los ceros a la izquierda cuentan. Pedido de la Dirección, 02/11/2026. Alimenta el reporte R-10.")
                .HasColumnName("codigo_barras");
            entity.Property(e => e.CodigoInterno)
                .HasMaxLength(40)
                .HasColumnName("codigo_interno");
            entity.Property(e => e.CodigoOriginal)
                .HasMaxLength(60)
                .HasComment("Código original del repuesto (C4, D-S8-01, 12/12/2026). Normalizado: sin espacios en los extremos y en mayúsculas. NULL = no cargado. Sin unicidad: la marca distingue dos artículos con el mismo original.")
                .HasColumnName("codigo_original");
            entity.Property(e => e.FechaAlta)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_alta");
            entity.Property(e => e.FechaBaja).HasColumnName("fecha_baja");
            entity.Property(e => e.Marca)
                .HasMaxLength(60)
                .HasComment("Marca del repuesto (C4, D-S8-01, 12/12/2026), como se escribió, sin espacios en los extremos. NULL = no cargada.")
                .HasColumnName("marca");
            entity.Property(e => e.MotivoBaja).HasColumnName("motivo_baja");
            entity.Property(e => e.Nombre)
                .HasMaxLength(200)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("nombre");
            entity.Property(e => e.PrecioCosto)
                .HasPrecision(14, 2)
                .HasComment("DENORMALIZACIÓN DELIBERADA: valor derivado del último registro válido de articulo_historial_compra. Se mantiene acá para no recalcularlo en cada consulta del comparador.")
                .HasColumnName("precio_costo");
            entity.Property(e => e.UltimoProveedorId).HasColumnName("ultimo_proveedor_id");

            entity.HasOne(d => d.UltimoProveedor).WithMany(p => p.Articulo)
                .HasForeignKey(d => d.UltimoProveedorId)
                .HasConstraintName("articulo_ultimo_proveedor_id_fkey");
        });

        modelBuilder.Entity<ArticuloCodigoAlternativo>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("articulo_codigo_alternativo_pkey");

            entity.ToTable("articulo_codigo_alternativo", tb => tb.HasComment("Códigos de los proveedores para cada artículo propio. Es la vinculación con el catálogo: proveedor_articulo se cruza por (proveedor_id, codigo). Un artículo puede tener varios códigos del mismo proveedor; cada código de un proveedor apunta a un solo artículo (D2 revisada, D-S7-06, 25/11/2026)."));

            entity.HasIndex(e => new { e.ProveedorId, e.Codigo }, "codigo_alt_proveedor_codigo_unico").IsUnique();

            entity.HasIndex(e => e.ArticuloId, "ix_codigo_alt_articulo");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.Codigo)
                .HasMaxLength(60)
                .HasColumnName("codigo");
            entity.Property(e => e.FechaRetiro)
                .HasComment("Cuándo se retiró el código al desvincularlo porque figura en una factura de compra (054 CA8). NULL = vigente. Un código retirado no aparece en búsquedas, comparador, candidatos ni compras nuevas, y no se vuelve a vincular (PS-02, 29/11/2026).")
                .HasColumnName("fecha_retiro");
            entity.Property(e => e.FechaVinculacion)
                .HasComment("Cuándo se vinculó. NULL si y solo si usuario_id es NULL (aca_vinculacion_coherente).")
                .HasColumnName("fecha_vinculacion");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.UsuarioId)
                .HasComment("Quién vinculó este código del proveedor al artículo (054 CA1). NULL en los códigos de antes del 16 y en los cargados desde la ficha del artículo (D-S7-07, 25/11/2026).")
                .HasColumnName("usuario_id");
            entity.Property(e => e.UsuarioRetiroId)
                .HasComment("Quién retiró el código. NULL si y solo si fecha_retiro es NULL (aca_retiro_coherente).")
                .HasColumnName("usuario_retiro_id");

            entity.HasOne(d => d.Articulo).WithMany(p => p.ArticuloCodigoAlternativo)
                .HasForeignKey(d => d.ArticuloId)
                .HasConstraintName("articulo_codigo_alternativo_articulo_id_fkey");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.ArticuloCodigoAlternativo)
                .HasForeignKey(d => d.ProveedorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("articulo_codigo_alternativo_proveedor_id_fkey");

            entity.HasOne(d => d.Usuario).WithMany(p => p.ArticuloCodigoAlternativoUsuario)
                .HasForeignKey(d => d.UsuarioId)
                .HasConstraintName("articulo_codigo_alternativo_usuario_id_fkey");

            entity.HasOne(d => d.UsuarioRetiro).WithMany(p => p.ArticuloCodigoAlternativoUsuarioRetiro)
                .HasForeignKey(d => d.UsuarioRetiroId)
                .HasConstraintName("articulo_codigo_alternativo_usuario_retiro_id_fkey");
        });

        modelBuilder.Entity<ArticuloHistorialBaja>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("articulo_historial_baja_pkey");

            entity.ToTable("articulo_historial_baja");

            entity.HasIndex(e => new { e.ArticuloId, e.FechaBaja }, "ix_articulo_hist_baja").IsDescending(false, true);

            entity.HasIndex(e => e.ArticuloId, "ux_articulo_hist_abierta")
                .IsUnique()
                .HasFilter("(fecha_reactivacion IS NULL)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.FechaBaja).HasColumnName("fecha_baja");
            entity.Property(e => e.FechaReactivacion).HasColumnName("fecha_reactivacion");
            entity.Property(e => e.Motivo).HasColumnName("motivo");
            entity.Property(e => e.UsuarioBajaId).HasColumnName("usuario_baja_id");
            entity.Property(e => e.UsuarioReactivacionId).HasColumnName("usuario_reactivacion_id");

            entity.HasOne(d => d.Articulo).WithOne(p => p.ArticuloHistorialBaja)
                .HasForeignKey<ArticuloHistorialBaja>(d => d.ArticuloId)
                .HasConstraintName("articulo_historial_baja_articulo_id_fkey");

            entity.HasOne(d => d.UsuarioBaja).WithMany(p => p.ArticuloHistorialBajaUsuarioBaja)
                .HasForeignKey(d => d.UsuarioBajaId)
                .HasConstraintName("articulo_historial_baja_usuario_baja_id_fkey");

            entity.HasOne(d => d.UsuarioReactivacion).WithMany(p => p.ArticuloHistorialBajaUsuarioReactivacion)
                .HasForeignKey(d => d.UsuarioReactivacionId)
                .HasConstraintName("articulo_historial_baja_usuario_reactivacion_id_fkey");
        });

        modelBuilder.Entity<ArticuloHistorialCompra>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("articulo_historial_compra_pkey");

            entity.ToTable("articulo_historial_compra");

            entity.HasIndex(e => new { e.ArticuloId, e.Fecha }, "ix_historial_articulo")
                .IsDescending(false, true)
                .HasFilter("(NOT anulado)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Anulado).HasColumnName("anulado");
            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.FacturaCompraId).HasColumnName("factura_compra_id");
            entity.Property(e => e.Fecha).HasColumnName("fecha");
            entity.Property(e => e.PrecioCosto)
                .HasPrecision(14, 2)
                .HasColumnName("precio_costo");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");

            entity.HasOne(d => d.Articulo).WithMany(p => p.ArticuloHistorialCompra)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("articulo_historial_compra_articulo_id_fkey");

            entity.HasOne(d => d.FacturaCompra).WithMany(p => p.ArticuloHistorialCompraFacturaCompra)
                .HasForeignKey(d => d.FacturaCompraId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_historial_factura");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.ArticuloHistorialCompra)
                .HasForeignKey(d => d.ProveedorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("articulo_historial_compra_proveedor_id_fkey");

            entity.HasOne(d => d.FacturaCompraNavigation).WithMany(p => p.ArticuloHistorialCompraFacturaCompraNavigation)
                .HasPrincipalKey(p => new { p.Id, p.ProveedorId })
                .HasForeignKey(d => new { d.FacturaCompraId, d.ProveedorId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("articulo_historial_compra_factura_proveedor_fkey");
        });

        modelBuilder.Entity<ArticuloPrecioModalidad>(entity =>
        {
            entity.HasKey(e => new { e.ArticuloId, e.Modalidad }).HasName("articulo_precio_modalidad_pkey");

            entity.ToTable("articulo_precio_modalidad", tb => tb.HasComment("D1: precios de venta por articulo y modalidad. Formula: precio = valor_de_la_base * (1 + porcentaje/100). Lista = +50% sobre CostoArticulo. Costo = 0% sobre CostoArticulo. EfectivoTransferencia = -10% sobre PrecioLista. Tarjeta3/Tarjeta6: base y porcentaje NULL hasta que la tasa este definida. CasoEspecial: sin formula, precio manual. La unica regla de calculo del sistema vive en CalcularPreciosArticuloUseCase."));

            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.Modalidad)
                .HasMaxLength(24)
                .HasComment("Nombre exacto del miembro del enum Modalidad. Seis valores, sin id numerico.")
                .HasColumnName("modalidad");
            entity.Property(e => e.Base)
                .HasMaxLength(16)
                .HasComment("Sobre que se aplica el porcentaje: CostoArticulo (el campo costo del articulo) o PrecioLista (el precio de la modalidad Lista del mismo articulo). NULL cuando no hay formula. OJO: CostoArticulo NO es la modalidad Costo.")
                .HasColumnName("base");
            entity.Property(e => e.CalculoManual)
                .HasComment("true = lo fijo una persona. El recalculo automatico de la Fase 6 filtra por false y no lo pisa.")
                .HasColumnName("calculo_manual");
            entity.Property(e => e.FechaCalculo)
                .HasComment("Cuando se estampo este precio.")
                .HasColumnName("fecha_calculo");
            entity.Property(e => e.Porcentaje)
                .HasPrecision(6, 2)
                .HasComment("Porcentaje sobre el valor de `base`. Admite negativos hasta -100: EfectivoTransferencia es un descuento (-10) sobre PrecioLista. NULL si no hay formula (CasoEspecial) o la tasa no esta definida (Tarjeta3/Tarjeta6).")
                .HasColumnName("porcentaje");
            entity.Property(e => e.Precio)
                .HasPrecision(12, 2)
                .HasComment("Precio estampado. NULL cuando no se pudo calcular. Nunca cero por defecto.")
                .HasColumnName("precio");
            entity.Property(e => e.UsuarioId)
                .HasComment("Quien fijo el precio manual. NULL en los calculados.")
                .HasColumnName("usuario_id");

            entity.HasOne(d => d.Articulo).WithMany(p => p.ArticuloPrecioModalidad)
                .HasForeignKey(d => d.ArticuloId)
                .HasConstraintName("articulo_precio_modalidad_articulo_fkey");

            entity.HasOne(d => d.Usuario).WithMany(p => p.ArticuloPrecioModalidad)
                .HasForeignKey(d => d.UsuarioId)
                .HasConstraintName("articulo_precio_modalidad_usuario_fkey");
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("cliente_pkey");

            entity.ToTable("cliente");

            entity.HasIndex(e => e.Codigo, "cliente_codigo_key").IsUnique();

            entity.HasIndex(e => e.CuitCuil, "cliente_cuit_cuil_key").IsUnique();

            entity.HasIndex(e => e.RazonSocial, "ix_cliente_razon_social").UseCollation(new[] { "es-AR-x-icu" });

            entity.HasIndex(e => e.RazonSocial, "ix_cliente_razon_social_trgm")
                .HasMethod("gin")
                .HasOperators(new[] { "gin_trgm_ops" })
                .UseCollation(new[] { "es-AR-x-icu" });

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(20)
                .HasComment("Clave de negocio, heredada de Multisoft. Reemplaza al CUIT como identificador único porque el sistema de origen no lo tiene cargado en la mayoría de los registros.")
                .HasColumnName("codigo");
            entity.Property(e => e.CondicionFiscal)
                .HasMaxLength(30)
                .HasColumnName("condicion_fiscal");
            entity.Property(e => e.CondicionPago)
                .HasMaxLength(60)
                .HasColumnName("condicion_pago");
            entity.Property(e => e.CuitCuil)
                .HasMaxLength(13)
                .HasColumnName("cuit_cuil");
            entity.Property(e => e.CuitSimulado)
                .HasComment("Verdadero cuando el CUIT fue generado por el equipo. Los simulados usan un bloque de documento que arranca en 90.000.000, inexistente entre los documentos reales.")
                .HasColumnName("cuit_simulado");
            entity.Property(e => e.Email)
                .HasMaxLength(120)
                .HasColumnName("email");
            entity.Property(e => e.FechaAlta)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_alta");
            entity.Property(e => e.FechaBaja).HasColumnName("fecha_baja");
            entity.Property(e => e.MotivoBaja).HasColumnName("motivo_baja");
            entity.Property(e => e.RazonSocial)
                .HasMaxLength(120)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("razon_social");
            entity.Property(e => e.TieneCuentaCorriente)
                .HasComment("Dato informativo. El sistema NO lleva saldo ni deuda: Cuentas a Cobrar está fuera del alcance, en coherencia con la exclusión de Cuentas a Pagar.")
                .HasColumnName("tiene_cuenta_corriente");
        });

        modelBuilder.Entity<ClienteDireccion>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("cliente_direccion_pkey");

            entity.ToTable("cliente_direccion");

            entity.HasIndex(e => e.ProvinciaId, "cliente_direccion_provincia_id_idx");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Barrio)
                .HasMaxLength(80)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("barrio");
            entity.Property(e => e.Calle)
                .HasMaxLength(120)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("calle");
            entity.Property(e => e.ClienteId).HasColumnName("cliente_id");
            entity.Property(e => e.CodigoPostal)
                .HasMaxLength(10)
                .HasColumnName("codigo_postal");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(40)
                .HasColumnName("descripcion");
            entity.Property(e => e.Localidad)
                .HasMaxLength(80)
                .HasComment("Texto libre, y es una decisión. El nombre de localidad NO determina la provincia: hay homónimos entre provincias (6 casos medidos en el origen), así que no hay dependencia transitiva que eliminar. Normalizarla exigiría el par (nombre, provincia) como clave, que es dato que el origen no trae.")
                .UseCollation("es-AR-x-icu")
                .HasColumnName("localidad");
            entity.Property(e => e.ProvinciaId)
                .HasComment("Reemplaza la columna de texto libre `provincia`. NULL significa provincia no registrada, que es lo que el origen expresaba con el centinela de código 0. Hallazgo N-5.")
                .HasColumnName("provincia_id");

            entity.HasOne(d => d.Cliente).WithMany(p => p.ClienteDireccion)
                .HasForeignKey(d => d.ClienteId)
                .HasConstraintName("cliente_direccion_cliente_id_fkey");

            entity.HasOne(d => d.Provincia).WithMany(p => p.ClienteDireccion)
                .HasForeignKey(d => d.ProvinciaId)
                .HasConstraintName("cliente_direccion_provincia_id_fkey");
        });

        modelBuilder.Entity<ClienteHistorialBaja>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("cliente_historial_baja_pkey");

            entity.ToTable("cliente_historial_baja", tb => tb.HasComment("Una fila por cada baja. fecha_reactivacion NULL = baja vigente. El índice único parcial impide dos bajas abiertas simultáneas del mismo cliente."));

            entity.HasIndex(e => new { e.ClienteId, e.FechaBaja }, "ix_cliente_hist_baja").IsDescending(false, true);

            entity.HasIndex(e => e.ClienteId, "ux_cliente_hist_abierta")
                .IsUnique()
                .HasFilter("(fecha_reactivacion IS NULL)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.ClienteId).HasColumnName("cliente_id");
            entity.Property(e => e.FechaBaja).HasColumnName("fecha_baja");
            entity.Property(e => e.FechaReactivacion).HasColumnName("fecha_reactivacion");
            entity.Property(e => e.Motivo).HasColumnName("motivo");
            entity.Property(e => e.UsuarioBajaId).HasColumnName("usuario_baja_id");
            entity.Property(e => e.UsuarioReactivacionId).HasColumnName("usuario_reactivacion_id");

            entity.HasOne(d => d.Cliente).WithOne(p => p.ClienteHistorialBaja)
                .HasForeignKey<ClienteHistorialBaja>(d => d.ClienteId)
                .HasConstraintName("cliente_historial_baja_cliente_id_fkey");

            entity.HasOne(d => d.UsuarioBaja).WithMany(p => p.ClienteHistorialBajaUsuarioBaja)
                .HasForeignKey(d => d.UsuarioBajaId)
                .HasConstraintName("cliente_historial_baja_usuario_baja_id_fkey");

            entity.HasOne(d => d.UsuarioReactivacion).WithMany(p => p.ClienteHistorialBajaUsuarioReactivacion)
                .HasForeignKey(d => d.UsuarioReactivacionId)
                .HasConstraintName("cliente_historial_baja_usuario_reactivacion_id_fkey");
        });

        modelBuilder.Entity<ClienteTelefono>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("cliente_telefono_pkey");

            entity.ToTable("cliente_telefono");

            entity.HasIndex(e => new { e.ClienteId, e.Numero }, "cliente_telefono_cliente_id_numero_key").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.ClienteId).HasColumnName("cliente_id");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(60)
                .HasColumnName("descripcion");
            entity.Property(e => e.Numero)
                .HasMaxLength(60)
                .HasColumnName("numero");

            entity.HasOne(d => d.Cliente).WithMany(p => p.ClienteTelefono)
                .HasForeignKey(d => d.ClienteId)
                .HasConstraintName("cliente_telefono_cliente_id_fkey");
        });

        modelBuilder.Entity<FacturaCompra>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("factura_compra_pkey");

            entity.ToTable("factura_compra", tb => tb.HasComment("Factura de compra de un proveedor. Importes en pesos argentinos: la empresa no opera en moneda extranjera (decisión D7, 07/10/2026). El sistema anterior admite moneda y cotización por comprobante y por línea (APS-005); acá queda excluido del alcance de forma deliberada. El destino de stock se carga por línea, no por comprobante (D9)."));

            entity.HasIndex(e => new { e.Id, e.ProveedorId }, "factura_compra_id_proveedor_unico").IsUnique();

            entity.HasIndex(e => new { e.ProveedorId, e.Numero }, "ux_factura_compra_numero_activa")
                .IsUnique()
                .HasFilter("((estado)::text = 'ACTIVA'::text)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.ConComprobanteFiscal)
                .HasDefaultValue(true)
                .HasComment("Indica si la operación se respaldó con comprobante fiscal. TRUE por defecto.")
                .HasColumnName("con_comprobante_fiscal");
            entity.Property(e => e.Estado)
                .HasMaxLength(10)
                .HasDefaultValueSql("'ACTIVA'::character varying")
                .HasColumnName("estado");
            entity.Property(e => e.FechaAnulacion).HasColumnName("fecha_anulacion");
            entity.Property(e => e.FechaEmision).HasColumnName("fecha_emision");
            entity.Property(e => e.FechaImputacion)
                .HasComment("Fecha a la que se imputa la compra, aparte de la emisión y el vencimiento (HU-FCO-06). Dato del comprobante, sin lógica financiera.")
                .HasColumnName("fecha_imputacion");
            entity.Property(e => e.FechaRegistro)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_registro");
            entity.Property(e => e.FechaVencimiento).HasColumnName("fecha_vencimiento");
            entity.Property(e => e.MotivoAnulacion).HasColumnName("motivo_anulacion");
            entity.Property(e => e.Numero)
                .HasMaxLength(30)
                .HasColumnName("numero");
            entity.Property(e => e.Origen)
                .HasMaxLength(10)
                .HasDefaultValueSql("'MANUAL'::character varying")
                .HasColumnName("origen");
            entity.Property(e => e.PercepcionGanancias)
                .HasPrecision(14, 2)
                .HasDefaultValue(0m)
                .HasComment("Percepción de Ganancias. Dato transcripto.")
                .HasColumnName("percepcion_ganancias");
            entity.Property(e => e.PercepcionIibb)
                .HasPrecision(14, 2)
                .HasDefaultValue(0m)
                .HasComment("Percepción de Ingresos Brutos. Dato transcripto, sin cálculo por jurisdicción.")
                .HasColumnName("percepcion_iibb");
            entity.Property(e => e.PercepcionIva)
                .HasPrecision(14, 2)
                .HasDefaultValue(0m)
                .HasComment("Percepción de IVA que el proveedor adiciona al comprobante. Dato transcripto del PDF: el sistema no calcula alícuotas ni liquida impuestos.")
                .HasColumnName("percepcion_iva");
            entity.Property(e => e.PercepcionMunicipal)
                .HasPrecision(14, 2)
                .HasDefaultValue(0m)
                .HasComment("Percepción municipal. Dato transcripto.")
                .HasColumnName("percepcion_municipal");
            entity.Property(e => e.ProveedorCodigo)
                .HasMaxLength(20)
                .HasComment("Código del proveedor tal como estaba al registrar la compra (054 CA9, D-S7-25). Lo escribe el registro.")
                .HasColumnName("proveedor_codigo");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.ProveedorRazonSocial)
                .HasMaxLength(120)
                .HasComment("Razón social del proveedor tal como estaba al registrar la compra (054 CA9, D-S7-25). La escribe el registro; las de antes del 17 se completaron con la del 29/11/2026.")
                .HasColumnName("proveedor_razon_social");
            entity.Property(e => e.TipoComprobante)
                .HasMaxLength(1)
                .HasComment("Tipo de ESTA factura (A o B). El A suma 21 % de IVA y se copia su número tal cual; el B no suma IVA y lleva 99 en el primer tramo del número (Sergio, 13/11/2026). NULL solo en facturas anteriores al script 09.")
                .HasColumnName("tipo_comprobante");
            entity.Property(e => e.UsuarioAnulacionId).HasColumnName("usuario_anulacion_id");
            entity.Property(e => e.UsuarioAutorizacionId)
                .HasComment("Quién autorizó la anulación cuando se pedía doble certificación (hasta el 23/11/2026). Desde la D-S7-04 anula un ADMINISTRADOR solo y queda NULL. Alimenta R-08.")
                .HasColumnName("usuario_autorizacion_id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.FacturaCompra)
                .HasForeignKey(d => d.ProveedorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("factura_compra_proveedor_id_fkey");

            entity.HasOne(d => d.UsuarioAnulacion).WithMany(p => p.FacturaCompraUsuarioAnulacion)
                .HasForeignKey(d => d.UsuarioAnulacionId)
                .HasConstraintName("factura_compra_usuario_anulacion_id_fkey");

            entity.HasOne(d => d.UsuarioAutorizacion).WithMany(p => p.FacturaCompraUsuarioAutorizacion)
                .HasForeignKey(d => d.UsuarioAutorizacionId)
                .HasConstraintName("factura_compra_usuario_autorizacion_id_fkey");

            entity.HasOne(d => d.Usuario).WithMany(p => p.FacturaCompraUsuario)
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("factura_compra_usuario_id_fkey");
        });

        modelBuilder.Entity<FacturaCompraDetalle>(entity =>
        {
            entity.HasKey(e => new { e.FacturaCompraId, e.ArticuloId, e.SucursalId }).HasName("factura_compra_detalle_pkey");

            entity.ToTable("factura_compra_detalle");

            entity.HasIndex(e => e.SucursalId, "ix_fc_detalle_sucursal");

            entity.HasIndex(e => e.CodigoProveedor, "ix_fcd_codigo_proveedor").HasFilter("(codigo_proveedor IS NOT NULL)");

            entity.Property(e => e.FacturaCompraId).HasColumnName("factura_compra_id");
            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.SucursalId)
                .HasComment("Destino de la mercadería de ESTA línea. Una factura puede repartirse entre Fragueiro y San Vicente, y el sistema anterior lo carga por línea (APS-005, columna «Dep.»). El stock se incrementa contra esta sucursal, no contra una del comprobante.")
                .HasColumnName("sucursal_id");
            entity.Property(e => e.AlicuotaIva)
                .HasPrecision(5, 2)
                .HasComment("Alícuota de IVA de la línea, la elegida al registrar (058 CA-003). No cambia si después cambia la del artículo (CA-008). NULL = línea sin dato, se lee como 21 %.")
                .HasColumnName("alicuota_iva");
            entity.Property(e => e.Cantidad)
                .HasPrecision(12, 3)
                .HasColumnName("cantidad");
            entity.Property(e => e.CodigoProveedor)
                .HasMaxLength(60)
                .HasComment("Código del proveedor con que se compró la línea, normalizado como en articulo_codigo_alternativo (054 CA7/CA8, 29/11/2026). NULL en las líneas de antes del 17 y en las cargadas sin código.")
                .HasColumnName("codigo_proveedor");
            entity.Property(e => e.CostoPrevio)
                .HasPrecision(14, 2)
                .HasComment("Costo del artículo justo antes de registrar esta línea. NULL = no tenía costo (desconocido, nunca cero). Al anular la factura, el costo vuelve a este valor si nadie lo cambió después (D-S7-03, 23/11/2026).")
                .HasColumnName("costo_previo");
            entity.Property(e => e.CostoPrevioGuardado)
                .HasComment("TRUE si la línea se registró guardando costo_previo (desde el script 13). FALSE en las anteriores: su anulación usa el último registro válido de articulo_historial_compra.")
                .HasColumnName("costo_previo_guardado");
            entity.Property(e => e.Descuento2Porcentaje)
                .HasPrecision(6, 2)
                .HasComment("Segundo descuento de la línea, sucesivo: se aplica sobre el neto del primero (HU-FCO-06; supuesto a confirmar con Sergio).")
                .HasColumnName("descuento_2_porcentaje");
            entity.Property(e => e.Descuento3Porcentaje)
                .HasPrecision(6, 2)
                .HasComment("Tercer descuento de la línea, sucesivo: se aplica sobre el neto del segundo.")
                .HasColumnName("descuento_3_porcentaje");
            entity.Property(e => e.Descuento4Porcentaje)
                .HasPrecision(6, 2)
                .HasComment("Cuarto descuento de la línea, sucesivo: se aplica sobre el neto del tercero. Para los descuentos externos por marca o por artículo, como el 5 % de pago contado de ETMAN, que no figura en la factura (Sergio, 17/11/2026, D-S6-15).")
                .HasColumnName("descuento_4_porcentaje");
            entity.Property(e => e.DescuentoPorcentaje)
                .HasPrecision(6, 2)
                .HasColumnName("descuento_porcentaje");
            entity.Property(e => e.PrecioUnitario)
                .HasPrecision(14, 2)
                .HasColumnName("precio_unitario");

            entity.HasOne(d => d.Articulo).WithMany(p => p.FacturaCompraDetalle)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("factura_compra_detalle_articulo_id_fkey");

            entity.HasOne(d => d.FacturaCompra).WithMany(p => p.FacturaCompraDetalle)
                .HasForeignKey(d => d.FacturaCompraId)
                .HasConstraintName("factura_compra_detalle_factura_compra_id_fkey");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.FacturaCompraDetalle)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("factura_compra_detalle_sucursal_id_fkey");
        });

        modelBuilder.Entity<FacturaVenta>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("factura_venta_pkey");

            entity.ToTable("factura_venta");

            entity.HasIndex(e => e.Numero, "ux_factura_venta_numero_activa")
                .IsUnique()
                .HasFilter("((estado)::text = 'ACTIVA'::text)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.ClienteId).HasColumnName("cliente_id");
            entity.Property(e => e.ConComprobanteFiscal)
                .HasDefaultValue(true)
                .HasComment("Indica si la operación se respaldó con comprobante fiscal. TRUE por defecto: es lo que el esquema afirmaba implícitamente al no tener la columna.")
                .HasColumnName("con_comprobante_fiscal");
            entity.Property(e => e.Estado)
                .HasMaxLength(10)
                .HasDefaultValueSql("'ACTIVA'::character varying")
                .HasColumnName("estado");
            entity.Property(e => e.Fecha).HasColumnName("fecha");
            entity.Property(e => e.FechaAnulacion).HasColumnName("fecha_anulacion");
            entity.Property(e => e.FechaRegistro)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_registro");
            entity.Property(e => e.MedioCobro)
                .HasMaxLength(30)
                .HasComment("Cómo se cobró ESTA venta. Distinto de cliente.condicion_pago, que es la condición acordada con el cliente: uno de cuenta corriente puede pagar una venta en efectivo, y ninguno de los dos datos se deduce del otro. Pedido de la Dirección, 02/11/2026. Alimenta el reporte R-14.")
                .HasColumnName("medio_cobro");
            entity.Property(e => e.MotivoAnulacion).HasColumnName("motivo_anulacion");
            entity.Property(e => e.Movil)
                .HasMaxLength(40)
                .HasColumnName("movil");
            entity.Property(e => e.Numero)
                .HasMaxLength(30)
                .HasColumnName("numero");
            entity.Property(e => e.OrdenCompra)
                .HasMaxLength(40)
                .HasColumnName("orden_compra");
            entity.Property(e => e.SucursalId).HasColumnName("sucursal_id");
            entity.Property(e => e.UsuarioAnulacionId).HasColumnName("usuario_anulacion_id");
            entity.Property(e => e.UsuarioAutorizacionId)
                .HasComment("Quién AUTORIZÓ la anulación, que tiene que ser una persona distinta de quien la pidió (doble certificación exigida por la Dirección, 02/11/2026). Que además tenga rol ADMINISTRADOR lo valida el caso de uso: depende de otra tabla y un CHECK no puede mirarla. Alimenta R-08 y modifica el RF-010.")
                .HasColumnName("usuario_autorizacion_id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");

            entity.HasOne(d => d.Cliente).WithMany(p => p.FacturaVenta)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("factura_venta_cliente_id_fkey");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.FacturaVenta)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("factura_venta_sucursal_id_fkey");

            entity.HasOne(d => d.UsuarioAnulacion).WithMany(p => p.FacturaVentaUsuarioAnulacion)
                .HasForeignKey(d => d.UsuarioAnulacionId)
                .HasConstraintName("factura_venta_usuario_anulacion_id_fkey");

            entity.HasOne(d => d.UsuarioAutorizacion).WithMany(p => p.FacturaVentaUsuarioAutorizacion)
                .HasForeignKey(d => d.UsuarioAutorizacionId)
                .HasConstraintName("factura_venta_usuario_autorizacion_id_fkey");

            entity.HasOne(d => d.Usuario).WithMany(p => p.FacturaVentaUsuario)
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("factura_venta_usuario_id_fkey");
        });

        modelBuilder.Entity<FacturaVentaDetalle>(entity =>
        {
            entity.HasKey(e => new { e.FacturaVentaId, e.ArticuloId }).HasName("factura_venta_detalle_pkey");

            entity.ToTable("factura_venta_detalle");

            entity.Property(e => e.FacturaVentaId).HasColumnName("factura_venta_id");
            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.Cantidad)
                .HasPrecision(12, 3)
                .HasColumnName("cantidad");
            entity.Property(e => e.PrecioUnitario)
                .HasPrecision(14, 2)
                .HasColumnName("precio_unitario");

            entity.HasOne(d => d.Articulo).WithMany(p => p.FacturaVentaDetalle)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("factura_venta_detalle_articulo_id_fkey");

            entity.HasOne(d => d.FacturaVenta).WithMany(p => p.FacturaVentaDetalle)
                .HasForeignKey(d => d.FacturaVentaId)
                .HasConstraintName("factura_venta_detalle_factura_venta_id_fkey");
        });

        modelBuilder.Entity<NotaCreditoCompra>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("nota_credito_compra_pkey");

            entity.ToTable("nota_credito_compra", tb => tb.HasComment("Nota de crédito de un proveedor (HU-FCO-07). Siempre tipo A: el número se copia exacto y el IVA es el 21 % del neto, que no se guarda. No cambia el costo de ningún artículo: es plata a favor en la cuenta corriente con el proveedor, que el sistema no lleva (Sergio, 18/11/2026)."));

            entity.HasIndex(e => new { e.Id, e.ProveedorId }, "ncc_id_proveedor_unico").IsUnique();

            entity.HasIndex(e => new { e.ProveedorId, e.Numero }, "ux_nota_credito_compra_numero_activa")
                .IsUnique()
                .HasFilter("((estado)::text = 'ACTIVA'::text)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Clase)
                .HasMaxLength(12)
                .HasComment("BONIFICACION: bonificación o diferencia de precio, solo importes, no mueve stock. DEVOLUCION: devolución de mercadería, mueve stock (nota_credito_compra_detalle).")
                .HasColumnName("clase");
            entity.Property(e => e.Estado)
                .HasMaxLength(10)
                .HasDefaultValueSql("'ACTIVA'::character varying")
                .HasColumnName("estado");
            entity.Property(e => e.FechaAnulacion).HasColumnName("fecha_anulacion");
            entity.Property(e => e.FechaEmision).HasColumnName("fecha_emision");
            entity.Property(e => e.FechaRegistro)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_registro");
            entity.Property(e => e.ImporteNeto)
                .HasPrecision(14, 2)
                .HasComment("Importe neto del comprobante, sin IVA ni percepciones. En una devolución también se transcribe: las líneas mueven stock, no plata.")
                .HasColumnName("importe_neto");
            entity.Property(e => e.MotivoAnulacion).HasColumnName("motivo_anulacion");
            entity.Property(e => e.Numero)
                .HasMaxLength(30)
                .HasColumnName("numero");
            entity.Property(e => e.Origen)
                .HasMaxLength(10)
                .HasDefaultValueSql("'MANUAL'::character varying")
                .HasColumnName("origen");
            entity.Property(e => e.PercepcionGanancias)
                .HasPrecision(14, 2)
                .HasColumnName("percepcion_ganancias");
            entity.Property(e => e.PercepcionIibb)
                .HasPrecision(14, 2)
                .HasColumnName("percepcion_iibb");
            entity.Property(e => e.PercepcionIva)
                .HasPrecision(14, 2)
                .HasColumnName("percepcion_iva");
            entity.Property(e => e.PercepcionMunicipal)
                .HasPrecision(14, 2)
                .HasColumnName("percepcion_municipal");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.UsuarioAnulacionId).HasColumnName("usuario_anulacion_id");
            entity.Property(e => e.UsuarioAutorizacionId)
                .HasComment("Quién autorizó la anulación cuando se pedía doble certificación (hasta el 23/11/2026). Desde la D-S7-04 anula un ADMINISTRADOR solo y queda NULL.")
                .HasColumnName("usuario_autorizacion_id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.NotaCreditoCompra)
                .HasForeignKey(d => d.ProveedorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("nota_credito_compra_proveedor_id_fkey");

            entity.HasOne(d => d.UsuarioAnulacion).WithMany(p => p.NotaCreditoCompraUsuarioAnulacion)
                .HasForeignKey(d => d.UsuarioAnulacionId)
                .HasConstraintName("nota_credito_compra_usuario_anulacion_id_fkey");

            entity.HasOne(d => d.UsuarioAutorizacion).WithMany(p => p.NotaCreditoCompraUsuarioAutorizacion)
                .HasForeignKey(d => d.UsuarioAutorizacionId)
                .HasConstraintName("nota_credito_compra_usuario_autorizacion_id_fkey");

            entity.HasOne(d => d.Usuario).WithMany(p => p.NotaCreditoCompraUsuario)
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("nota_credito_compra_usuario_id_fkey");
        });

        modelBuilder.Entity<NotaCreditoCompraDetalle>(entity =>
        {
            entity.HasKey(e => new { e.NotaCreditoCompraId, e.ArticuloId, e.SucursalId }).HasName("nota_credito_compra_detalle_pkey");

            entity.ToTable("nota_credito_compra_detalle", tb => tb.HasComment("Mercadería devuelta en una nota de crédito por devolución. Sin precio: la nota no cambia costos."));

            entity.Property(e => e.NotaCreditoCompraId).HasColumnName("nota_credito_compra_id");
            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.SucursalId)
                .HasComment("Origen de la mercadería de ESTA línea: la sucursal que la devuelve o el depósito Reclamos, elegido por línea como el destino de la factura (D9). El stock baja contra esta ubicación.")
                .HasColumnName("sucursal_id");
            entity.Property(e => e.AlicuotaIva)
                .HasPrecision(5, 2)
                .HasComment("En una devolución, la alícuota de la línea de la factura de ese artículo (058 CA-005, D-S7-27, Sergio 30/11/2026). NULL = sin dato, se lee como 21 %.")
                .HasColumnName("alicuota_iva");
            entity.Property(e => e.Cantidad)
                .HasPrecision(12, 3)
                .HasColumnName("cantidad");

            entity.HasOne(d => d.Articulo).WithMany(p => p.NotaCreditoCompraDetalle)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("nota_credito_compra_detalle_articulo_id_fkey");

            entity.HasOne(d => d.NotaCreditoCompra).WithMany(p => p.NotaCreditoCompraDetalle)
                .HasForeignKey(d => d.NotaCreditoCompraId)
                .HasConstraintName("nota_credito_compra_detalle_nota_credito_compra_id_fkey");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.NotaCreditoCompraDetalle)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("nota_credito_compra_detalle_sucursal_id_fkey");
        });

        modelBuilder.Entity<NotaCreditoCompraFactura>(entity =>
        {
            entity.HasKey(e => new { e.NotaCreditoCompraId, e.FacturaCompraId }).HasName("nota_credito_compra_factura_pkey");

            entity.ToTable("nota_credito_compra_factura", tb => tb.HasComment("Facturas de compra a las que corresponde una nota de crédito: muchos a muchos. Las dos FK compuestas con proveedor_id hacen que la base rechace una factura de otro proveedor (Sergio, 18/11/2026)."));

            entity.Property(e => e.NotaCreditoCompraId).HasColumnName("nota_credito_compra_id");
            entity.Property(e => e.FacturaCompraId).HasColumnName("factura_compra_id");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");

            entity.HasOne(d => d.FacturaCompra).WithMany(p => p.NotaCreditoCompraFactura)
                .HasPrincipalKey(p => new { p.Id, p.ProveedorId })
                .HasForeignKey(d => new { d.FacturaCompraId, d.ProveedorId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("nccf_factura_mismo_proveedor");

            entity.HasOne(d => d.NotaCreditoCompra).WithMany(p => p.NotaCreditoCompraFactura)
                .HasPrincipalKey(p => new { p.Id, p.ProveedorId })
                .HasForeignKey(d => new { d.NotaCreditoCompraId, d.ProveedorId })
                .HasConstraintName("nccf_nota_mismo_proveedor");
        });

        modelBuilder.Entity<PrecioProveedor>(entity =>
        {
            entity.HasKey(e => new { e.ArticuloId, e.ProveedorId }).HasName("precio_proveedor_pkey");

            entity.ToTable("precio_proveedor");

            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.FechaObtencion).HasColumnName("fecha_obtencion");
            entity.Property(e => e.Origen)
                .HasMaxLength(20)
                .HasColumnName("origen");
            entity.Property(e => e.PrecioBonificado)
                .HasPrecision(14, 2)
                .HasColumnName("precio_bonificado");
            entity.Property(e => e.PrecioLista)
                .HasPrecision(14, 2)
                .HasColumnName("precio_lista");

            entity.HasOne(d => d.Articulo).WithMany(p => p.PrecioProveedor)
                .HasForeignKey(d => d.ArticuloId)
                .HasConstraintName("precio_proveedor_articulo_id_fkey");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.PrecioProveedor)
                .HasForeignKey(d => d.ProveedorId)
                .HasConstraintName("precio_proveedor_proveedor_id_fkey");
        });

        modelBuilder.Entity<Proveedor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("proveedor_pkey");

            entity.ToTable("proveedor");

            entity.HasIndex(e => e.RazonSocial, "ix_proveedor_razon_social").UseCollation(new[] { "es-AR-x-icu" });

            entity.HasIndex(e => e.RazonSocial, "ix_proveedor_razon_social_trgm")
                .HasMethod("gin")
                .HasOperators(new[] { "gin_trgm_ops" })
                .UseCollation(new[] { "es-AR-x-icu" });

            entity.HasIndex(e => e.Codigo, "proveedor_codigo_key").IsUnique();

            entity.HasIndex(e => e.Cuit, "proveedor_cuit_key").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(20)
                .HasColumnName("codigo");
            entity.Property(e => e.CondicionFiscal)
                .HasMaxLength(30)
                .HasColumnName("condicion_fiscal");
            entity.Property(e => e.Cuit)
                .HasMaxLength(13)
                .HasColumnName("cuit");
            entity.Property(e => e.CuitSimulado).HasColumnName("cuit_simulado");
            entity.Property(e => e.Email)
                .HasMaxLength(120)
                .HasColumnName("email");
            entity.Property(e => e.FechaAlta)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_alta");
            entity.Property(e => e.FechaBaja).HasColumnName("fecha_baja");
            entity.Property(e => e.MotivoBaja).HasColumnName("motivo_baja");
            entity.Property(e => e.RazonSocial)
                .HasMaxLength(120)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("razon_social");
            entity.Property(e => e.TipoComprobanteHabitual)
                .HasMaxLength(1)
                .HasComment("Tipo de comprobante que el proveedor suele emitir (A o B). Solo el valor por defecto de la cabecera de una factura de compra: un proveedor puede emitir A y B indistintamente (Sergio, 13/11/2026). NULL = sin dato.")
                .HasColumnName("tipo_comprobante_habitual");
            entity.Property(e => e.UrlReferencia)
                .HasMaxLength(300)
                .HasComment("Página de precios del proveedor, usada por el comparador (HU-CMP-05). Ningún proveedor la tiene cargada en el sistema de origen: hay que relevarla.")
                .HasColumnName("url_referencia");
            entity.Property(e => e.VencimientoDias)
                .HasComment("Los días de vencimiento_modo: NULL en MANUAL y CONTADO; 7, 10, 20, 21, 25 o 30 en DIAS_CORRIDOS; 1 a 28 (el día del mes) en DIA_FIJO_MES_SIGUIENTE. Sergio vía Javi, 23/11/2026.")
                .HasColumnName("vencimiento_dias");
            entity.Property(e => e.VencimientoModo)
                .HasMaxLength(30)
                .HasDefaultValueSql("'MANUAL'::character varying")
                .HasComment("Cómo vence una factura de este proveedor, desde su fecha de emisión: MANUAL (no se calcula; se carga a mano, por defecto), CONTADO (el mismo día), DIAS_CORRIDOS (emisión + vencimiento_dias) o DIA_FIJO_MES_SIGUIENTE (el día vencimiento_dias del mes siguiente a la emisión). Sergio vía Javi, 23/11/2026.")
                .HasColumnName("vencimiento_modo");
        });

        modelBuilder.Entity<ProveedorArticulo>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("proveedor_articulo_pkey");

            entity.ToTable("proveedor_articulo", tb => tb.HasComment("Catálogo actual de cada proveedor, una fila por código del proveedor, que n8n reingesta en cada corrida con INSERT ... ON CONFLICT (proveedor_id, codigo) DO UPDATE (D-S7-01, 23/11/2026). La vinculación con un artículo propio es articulo_codigo_alternativo (mismo proveedor_id y codigo): no apunta al id de esta fila, así que reingestar no la pierde. HU-CMP-08 (055)."));

            entity.HasIndex(e => e.CodigoBarras, "ix_proveedor_articulo_codigo_barras").HasFilter("(codigo_barras IS NOT NULL)");

            entity.HasIndex(e => e.Nombre, "ix_proveedor_articulo_nombre_trgm")
                .HasMethod("gin")
                .HasOperators(new[] { "gin_trgm_ops" })
                .UseCollation(new[] { "es-AR-x-icu" });

            entity.HasIndex(e => new { e.ProveedorId, e.Codigo }, "proveedor_articulo_codigo_unico").IsUnique();

            entity.HasIndex(e => new { e.Id, e.ProveedorId }, "proveedor_articulo_id_proveedor_unico").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasComment("Lo que dice el proveedor: FALSE si lo publica como discontinuado. Si no informa nada, TRUE.")
                .HasColumnName("activo");
            entity.Property(e => e.AlicuotaIva)
                .HasPrecision(5, 2)
                .HasComment("Alícuota que informa el proveedor (21 = 21 %). NULL = no la informa (Expoyer: vatRate null): el comparador usa la del artículo propio o, sin ella, 21 % (D-S7-02).")
                .HasColumnName("alicuota_iva");
            entity.Property(e => e.Codigo)
                .HasMaxLength(60)
                .HasComment("Código comercial del artículo en el proveedor, el que viene en sus facturas (Expoyer: commercialCode, «C 000100 14 E»). Clave de la reingesta junto con proveedor_id, y el que se cruza con articulo_codigo_alternativo.codigo.")
                .HasColumnName("codigo");
            entity.Property(e => e.CodigoBarras)
                .HasMaxLength(40)
                .HasColumnName("codigo_barras");
            entity.Property(e => e.Descripcion).HasColumnName("descripcion");
            entity.Property(e => e.DetalleTecnico)
                .HasComment("Ficha técnica aplanada: «CLAVE: valor | CLAVE: valor».")
                .HasColumnName("detalle_tecnico");
            entity.Property(e => e.EstadoStock)
                .HasMaxLength(12)
                .HasComment("Disponibilidad que informa el proveedor en el depósito que le sirve a La Central (Expoyer: CORDOBA; 1 = HAY, 3 = NO_HAY, 2 = A_CONFIRMAR hasta que Sergio diga qué es). NULL = no informa.")
                .HasColumnName("estado_stock");
            entity.Property(e => e.FechaOrigen)
                .HasComment("Fecha que el sitio del proveedor da para el dato (actualización del precio), si la da.")
                .HasColumnName("fecha_origen");
            entity.Property(e => e.IdExterno)
                .HasMaxLength(100)
                .HasComment("Identificador del renglón en el portal del proveedor (Expoyer: internalCode, «C00010014E»).")
                .HasColumnName("id_externo");
            entity.Property(e => e.Marca)
                .HasMaxLength(120)
                .HasComment("Marca del PRODUCTO (Expoyer: supplier.name). No la del vehículo (brandName).")
                .HasColumnName("marca");
            entity.Property(e => e.Nombre)
                .HasMaxLength(300)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("nombre");
            entity.Property(e => e.NumeroOriginal)
                .HasMaxLength(300)
                .HasComment("Número original de fabricante; puede traer varios separados por « / » (Expoyer: familyCode).")
                .HasColumnName("numero_original");
            entity.Property(e => e.PrecioLista)
                .HasPrecision(14, 2)
                .HasComment("Precio de lista del proveedor, sin IVA (Expoyer: basePrice).")
                .HasColumnName("precio_lista");
            entity.Property(e => e.PrecioNeto)
                .HasPrecision(14, 2)
                .HasComment("Costo neto, sin IVA, con el descuento del cliente (Expoyer: discountedPrice = lista × (1 − 61,08 %) × (1 − 15 %), validado contra su factura). Desconocido es NULL, nunca cero.")
                .HasColumnName("precio_neto");
            entity.Property(e => e.PrecioPagoAnticipado)
                .HasPrecision(14, 2)
                .HasComment("Neto con pago anticipado, si el proveedor lo informa (Expoyer: earlyPaymentPrice). El precio de venta que muestra el portal (salePrice, neto + margen de la vista cliente) NO se guarda.")
                .HasColumnName("precio_pago_anticipado");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.Rubro)
                .HasMaxLength(120)
                .HasComment("Rubro del proveedor, en sus palabras (Expoyer: category.name). No es un rubro de La Central.")
                .HasColumnName("rubro");
            entity.Property(e => e.Stock)
                .HasPrecision(14, 2)
                .HasComment("Cantidad, solo si el proveedor la informa (Expoyer no). NULL = no informa, nunca cero.")
                .HasColumnName("stock");
            entity.Property(e => e.UltimaCorridaId)
                .HasComment("Última corrida que leyó este renglón. Al cerrar en SUCCESS, lo que no tenga esta corrida se marca vencido.")
                .HasColumnName("ultima_corrida_id");
            entity.Property(e => e.UltimaLectura)
                .HasDefaultValueSql("now()")
                .HasColumnName("ultima_lectura");
            entity.Property(e => e.UrlImagen)
                .HasMaxLength(1000)
                .HasComment("URL de la imagen en el sitio del proveedor. Las imágenes no se descargan.")
                .HasColumnName("url_imagen");
            entity.Property(e => e.UrlProducto)
                .HasMaxLength(1000)
                .HasComment("URL del artículo en el sitio del proveedor, como la trae el scrape (034 CA-004, D-S7-34, 11/12/2026). La escribe n8n con b) ($20). NULL = no informada: el comparador usa proveedor.url_referencia. Solo http/https (proveedor_articulo_url_producto_http).")
                .HasColumnName("url_producto");
            entity.Property(e => e.Vencido)
                .HasComment("TRUE = no vino en la última corrida SUCCESS completa del proveedor. No se borra: conserva su vinculación y su historial, y vuelve a FALSE si reaparece (055 CA-003).")
                .HasColumnName("vencido");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.ProveedorArticulo)
                .HasForeignKey(d => d.ProveedorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("proveedor_articulo_proveedor_id_fkey");

            entity.HasOne(d => d.ScrapeCorrida).WithMany(p => p.ProveedorArticulo)
                .HasPrincipalKey(p => new { p.Id, p.ProveedorId })
                .HasForeignKey(d => new { d.UltimaCorridaId, d.ProveedorId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("proveedor_articulo_corrida_mismo_proveedor");
        });

        modelBuilder.Entity<ProveedorArticuloHistorial>(entity =>
        {
            entity.HasKey(e => new { e.ProveedorArticuloId, e.CorridaId }).HasName("proveedor_articulo_historial_pkey");

            entity.ToTable("proveedor_articulo_historial", tb => tb.HasComment("Precios y stock de cada renglón del catálogo en cada corrida (RF-016). Una fila por (renglón, corrida): un renglón repetido dentro de la misma corrida (un rubro bajado en los dos sentidos) no duplica. Crece ~100.000 filas por corrida y proveedor. Las dos FK compuestas con proveedor_id impiden mezclar proveedores. HU-CMP-08 (055)."));

            entity.HasIndex(e => e.CorridaId, "ix_pah_corrida");

            entity.Property(e => e.ProveedorArticuloId).HasColumnName("proveedor_articulo_id");
            entity.Property(e => e.CorridaId).HasColumnName("corrida_id");
            entity.Property(e => e.EstadoStock)
                .HasMaxLength(12)
                .HasColumnName("estado_stock");
            entity.Property(e => e.FechaLectura)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_lectura");
            entity.Property(e => e.PrecioLista)
                .HasPrecision(14, 2)
                .HasColumnName("precio_lista");
            entity.Property(e => e.PrecioNeto)
                .HasPrecision(14, 2)
                .HasColumnName("precio_neto");
            entity.Property(e => e.PrecioPagoAnticipado)
                .HasPrecision(14, 2)
                .HasColumnName("precio_pago_anticipado");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.Stock)
                .HasPrecision(14, 2)
                .HasColumnName("stock");

            entity.HasOne(d => d.ScrapeCorrida).WithMany(p => p.ProveedorArticuloHistorial)
                .HasPrincipalKey(p => new { p.Id, p.ProveedorId })
                .HasForeignKey(d => new { d.CorridaId, d.ProveedorId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pah_corrida_mismo_proveedor");

            entity.HasOne(d => d.ProveedorArticulo).WithMany(p => p.ProveedorArticuloHistorial)
                .HasPrincipalKey(p => new { p.Id, p.ProveedorId })
                .HasForeignKey(d => new { d.ProveedorArticuloId, d.ProveedorId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pah_articulo_mismo_proveedor");
        });

        modelBuilder.Entity<ProveedorCredencial>(entity =>
        {
            entity.HasKey(e => e.ProveedorId).HasName("proveedor_credencial_pkey");

            entity.ToTable("proveedor_credencial");

            entity.Property(e => e.ProveedorId)
                .ValueGeneratedNever()
                .HasColumnName("proveedor_id");
            entity.Property(e => e.FechaAlta)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_alta");
            entity.Property(e => e.SecretoCifrado)
                .HasComment("Contraseña cifrada por la aplicación. La base nunca almacena el valor en claro.")
                .HasColumnName("secreto_cifrado");
            entity.Property(e => e.Usuario)
                .HasMaxLength(120)
                .HasColumnName("usuario");
            entity.Property(e => e.Vigente)
                .HasDefaultValue(true)
                .HasColumnName("vigente");

            entity.HasOne(d => d.Proveedor).WithOne(p => p.ProveedorCredencial)
                .HasForeignKey<ProveedorCredencial>(d => d.ProveedorId)
                .HasConstraintName("proveedor_credencial_proveedor_id_fkey");
        });

        modelBuilder.Entity<ProveedorDireccion>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("proveedor_direccion_pkey");

            entity.ToTable("proveedor_direccion");

            entity.HasIndex(e => e.ProvinciaId, "proveedor_direccion_provincia_id_idx");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Barrio)
                .HasMaxLength(80)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("barrio");
            entity.Property(e => e.Calle)
                .HasMaxLength(120)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("calle");
            entity.Property(e => e.CodigoPostal)
                .HasMaxLength(10)
                .HasColumnName("codigo_postal");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(40)
                .HasColumnName("descripcion");
            entity.Property(e => e.Localidad)
                .HasMaxLength(80)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("localidad");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.ProvinciaId)
                .HasComment("Reemplaza la columna de texto libre `provincia`. NULL significa provincia no registrada. Hallazgo N-5.")
                .HasColumnName("provincia_id");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.ProveedorDireccion)
                .HasForeignKey(d => d.ProveedorId)
                .HasConstraintName("proveedor_direccion_proveedor_id_fkey");

            entity.HasOne(d => d.Provincia).WithMany(p => p.ProveedorDireccion)
                .HasForeignKey(d => d.ProvinciaId)
                .HasConstraintName("proveedor_direccion_provincia_id_fkey");
        });

        modelBuilder.Entity<ProveedorHistorialBaja>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("proveedor_historial_baja_pkey");

            entity.ToTable("proveedor_historial_baja");

            entity.HasIndex(e => new { e.ProveedorId, e.FechaBaja }, "ix_proveedor_hist_baja").IsDescending(false, true);

            entity.HasIndex(e => e.ProveedorId, "ux_proveedor_hist_abierta")
                .IsUnique()
                .HasFilter("(fecha_reactivacion IS NULL)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.FechaBaja).HasColumnName("fecha_baja");
            entity.Property(e => e.FechaReactivacion).HasColumnName("fecha_reactivacion");
            entity.Property(e => e.Motivo).HasColumnName("motivo");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.UsuarioBajaId).HasColumnName("usuario_baja_id");
            entity.Property(e => e.UsuarioReactivacionId).HasColumnName("usuario_reactivacion_id");

            entity.HasOne(d => d.Proveedor).WithOne(p => p.ProveedorHistorialBaja)
                .HasForeignKey<ProveedorHistorialBaja>(d => d.ProveedorId)
                .HasConstraintName("proveedor_historial_baja_proveedor_id_fkey");

            entity.HasOne(d => d.UsuarioBaja).WithMany(p => p.ProveedorHistorialBajaUsuarioBaja)
                .HasForeignKey(d => d.UsuarioBajaId)
                .HasConstraintName("proveedor_historial_baja_usuario_baja_id_fkey");

            entity.HasOne(d => d.UsuarioReactivacion).WithMany(p => p.ProveedorHistorialBajaUsuarioReactivacion)
                .HasForeignKey(d => d.UsuarioReactivacionId)
                .HasConstraintName("proveedor_historial_baja_usuario_reactivacion_id_fkey");
        });

        modelBuilder.Entity<ProveedorTelefono>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("proveedor_telefono_pkey");

            entity.ToTable("proveedor_telefono");

            entity.HasIndex(e => new { e.ProveedorId, e.Numero }, "proveedor_telefono_proveedor_id_numero_key").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(60)
                .HasColumnName("descripcion");
            entity.Property(e => e.Numero)
                .HasMaxLength(60)
                .HasColumnName("numero");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.ProveedorTelefono)
                .HasForeignKey(d => d.ProveedorId)
                .HasConstraintName("proveedor_telefono_proveedor_id_fkey");
        });

        modelBuilder.Entity<Provincia>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("provincia_pkey");

            entity.ToTable("provincia", tb => tb.HasComment("Provincias argentinas en uso. Elimina la dependencia transitiva de las dos tablas de dirección, donde el nombre viajaba como texto libre por fila. Hallazgo N-5. El centinela «< Prov.NO Registrada» del sistema anterior no se carga: su equivalente acá es la clave ajena en NULL."));

            entity.HasIndex(e => e.Nombre, "provincia_nombre_unico").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Nombre)
                .HasMaxLength(60)
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<Rol>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("rol_pkey");

            entity.ToTable("rol");

            entity.HasIndex(e => e.Nombre, "rol_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.Nombre)
                .HasMaxLength(20)
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<ScrapeCorrida>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("scrape_corrida_pkey");

            entity.ToTable("scrape_corrida", tb => tb.HasComment("Cada lectura del catálogo de un proveedor que hace n8n (D-S7-01, 23/11/2026). Se abre en RUNNING y se cierra en SUCCESS o FAILED con la cantidad de ítems leídos (la cuenta del historial de la corrida). A lo sumo una RUNNING por proveedor. HU-CMP-08 (055)."));

            entity.HasIndex(e => new { e.Id, e.ProveedorId }, "scrape_corrida_id_proveedor_unico").IsUnique();

            entity.HasIndex(e => new { e.ProveedorId, e.Estado }, "ux_scrape_corrida_en_curso")
                .IsUnique()
                .HasFilter("((estado)::text = 'RUNNING'::text)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.CantidadItems).HasColumnName("cantidad_items");
            entity.Property(e => e.EjecucionN8n)
                .HasMaxLength(100)
                .HasComment("Id de la ejecución de n8n ($execution.id), para encontrarla en su historial.")
                .HasColumnName("ejecucion_n8n");
            entity.Property(e => e.Estado)
                .HasMaxLength(10)
                .HasDefaultValueSql("'RUNNING'::character varying")
                .HasColumnName("estado");
            entity.Property(e => e.Fin).HasColumnName("fin");
            entity.Property(e => e.Inicio)
                .HasDefaultValueSql("now()")
                .HasColumnName("inicio");
            entity.Property(e => e.MensajeError).HasColumnName("mensaje_error");
            entity.Property(e => e.ProveedorId).HasColumnName("proveedor_id");
            entity.Property(e => e.TotalInformado)
                .HasComment("Total de artículos que informó el sitio en el sondeo inicial (página de 1 artículo). Se compara con cantidad_items al cerrar.")
                .HasColumnName("total_informado");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.ScrapeCorrida)
                .HasForeignKey(d => d.ProveedorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("scrape_corrida_proveedor_id_fkey");
        });

        modelBuilder.Entity<Stock>(entity =>
        {
            entity.HasKey(e => new { e.ArticuloId, e.SucursalId }).HasName("stock_pkey");

            entity.ToTable("stock", tb => tb.HasComment("Existencia por artículo y ubicación. Admite valores negativos: la venta sin stock no se bloquea (HU-STK-03)."));

            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.SucursalId).HasColumnName("sucursal_id");
            entity.Property(e => e.Cantidad)
                .HasPrecision(12, 3)
                .HasColumnName("cantidad");
            entity.Property(e => e.Minimo)
                .HasPrecision(12, 3)
                .HasComment("Punto de reposición de ese artículo en ESA sucursal. 0 = sin piso definido, y por eso no genera alerta: un piso inventado produciría alertas falsas para todo el catálogo. Va en stock y no en articulo porque el mínimo es por sucursal. Pedido de la Dirección, 02/11/2026. Alimenta el reporte R-11.")
                .HasColumnName("minimo");
            entity.Property(e => e.UbicacionDeposito)
                .HasMaxLength(60)
                .HasComment("Posición física del artículo en el depósito de ESA sucursal. Estaba en `articulo`, donde un solo campo tenía que servir para todos los locales. Migró con el valor replicado desde articulo: en el origen el dato era único para todas las sucursales, así que la réplica conserva la información que había. Hallazgo N-9.")
                .HasColumnName("ubicacion_deposito");

            entity.HasOne(d => d.Articulo).WithMany(p => p.Stock)
                .HasForeignKey(d => d.ArticuloId)
                .HasConstraintName("stock_articulo_id_fkey");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.Stock)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("stock_sucursal_id_fkey");
        });

        modelBuilder.Entity<Sucursal>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("sucursal_pkey");

            entity.ToTable("sucursal");

            entity.HasIndex(e => e.Codigo, "sucursal_codigo_key").IsUnique();

            entity.HasIndex(e => e.EsReclamos, "ux_sucursal_reclamos")
                .IsUnique()
                .HasFilter("es_reclamos");

            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasMaxLength(2)
                .IsFixedLength()
                .HasColumnName("codigo");
            entity.Property(e => e.EsReclamos)
                .HasComment("TRUE solo para el depósito Reclamos, donde el negocio sigue la mercadería en reclamo al proveedor. Es una ubicación más (stock, transferencias, origen de una devolución), pero no es destino de una factura de compra (HU-FCO-07, D-S6-20, 18/11/2026).")
                .HasColumnName("es_reclamos");
            entity.Property(e => e.Nombre)
                .HasMaxLength(60)
                .UseCollation("es-AR-x-icu")
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<Transferencia>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("transferencia_pkey");

            entity.ToTable("transferencia");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Fecha)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha");
            entity.Property(e => e.Observaciones).HasColumnName("observaciones");
            entity.Property(e => e.SucursalDestinoId).HasColumnName("sucursal_destino_id");
            entity.Property(e => e.SucursalOrigenId).HasColumnName("sucursal_origen_id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");

            entity.HasOne(d => d.SucursalDestino).WithMany(p => p.TransferenciaSucursalDestino)
                .HasForeignKey(d => d.SucursalDestinoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("transferencia_sucursal_destino_id_fkey");

            entity.HasOne(d => d.SucursalOrigen).WithMany(p => p.TransferenciaSucursalOrigen)
                .HasForeignKey(d => d.SucursalOrigenId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("transferencia_sucursal_origen_id_fkey");

            entity.HasOne(d => d.Usuario).WithMany(p => p.Transferencia)
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("transferencia_usuario_id_fkey");
        });

        modelBuilder.Entity<TransferenciaDetalle>(entity =>
        {
            entity.HasKey(e => new { e.TransferenciaId, e.ArticuloId }).HasName("transferencia_detalle_pkey");

            entity.ToTable("transferencia_detalle");

            entity.Property(e => e.TransferenciaId).HasColumnName("transferencia_id");
            entity.Property(e => e.ArticuloId).HasColumnName("articulo_id");
            entity.Property(e => e.Cantidad)
                .HasPrecision(12, 3)
                .HasColumnName("cantidad");

            entity.HasOne(d => d.Articulo).WithMany(p => p.TransferenciaDetalle)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("transferencia_detalle_articulo_id_fkey");

            entity.HasOne(d => d.Transferencia).WithMany(p => p.TransferenciaDetalle)
                .HasForeignKey(d => d.TransferenciaId)
                .HasConstraintName("transferencia_detalle_transferencia_id_fkey");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("usuario_pkey");

            entity.ToTable("usuario", tb => tb.HasComment("Un usuario representa un puesto de trabajo, no una persona. La trazabilidad alcanza a la terminal desde la que se operó."));

            entity.HasIndex(e => e.NombreUsuario, "usuario_nombre_usuario_key").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.FechaAlta)
                .HasDefaultValueSql("now()")
                .HasColumnName("fecha_alta");
            entity.Property(e => e.FechaBaja).HasColumnName("fecha_baja");
            entity.Property(e => e.HashContrasena)
                .HasMaxLength(255)
                .HasColumnName("hash_contrasena");
            entity.Property(e => e.MotivoBaja).HasColumnName("motivo_baja");
            entity.Property(e => e.NombreUsuario)
                .HasMaxLength(30)
                .HasColumnName("nombre_usuario");
            entity.Property(e => e.RolId).HasColumnName("rol_id");
            entity.Property(e => e.SucursalId).HasColumnName("sucursal_id");

            entity.HasOne(d => d.Rol).WithMany(p => p.Usuario)
                .HasForeignKey(d => d.RolId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("usuario_rol_id_fkey");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.Usuario)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("usuario_sucursal_id_fkey");
        });

        modelBuilder.Entity<UsuarioHistorialBaja>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("usuario_historial_baja_pkey");

            entity.ToTable("usuario_historial_baja");

            entity.HasIndex(e => new { e.UsuarioId, e.FechaBaja }, "ix_usuario_hist_baja").IsDescending(false, true);

            entity.HasIndex(e => e.UsuarioId, "ux_usuario_hist_abierta")
                .IsUnique()
                .HasFilter("(fecha_reactivacion IS NULL)");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.FechaBaja).HasColumnName("fecha_baja");
            entity.Property(e => e.FechaReactivacion).HasColumnName("fecha_reactivacion");
            entity.Property(e => e.Motivo).HasColumnName("motivo");
            entity.Property(e => e.UsuarioBajaId).HasColumnName("usuario_baja_id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");
            entity.Property(e => e.UsuarioReactivacionId).HasColumnName("usuario_reactivacion_id");

            entity.HasOne(d => d.UsuarioBaja).WithMany(p => p.UsuarioHistorialBajaUsuarioBaja)
                .HasForeignKey(d => d.UsuarioBajaId)
                .HasConstraintName("usuario_historial_baja_usuario_baja_id_fkey");

            entity.HasOne(d => d.Usuario).WithOne(p => p.UsuarioHistorialBajaUsuario)
                .HasForeignKey<UsuarioHistorialBaja>(d => d.UsuarioId)
                .HasConstraintName("usuario_historial_baja_usuario_id_fkey");

            entity.HasOne(d => d.UsuarioReactivacion).WithMany(p => p.UsuarioHistorialBajaUsuarioReactivacion)
                .HasForeignKey(d => d.UsuarioReactivacionId)
                .HasConstraintName("usuario_historial_baja_usuario_reactivacion_id_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
