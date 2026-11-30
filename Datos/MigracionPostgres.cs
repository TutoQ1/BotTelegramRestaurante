using Npgsql;

namespace Datos
{
    /// <summary>Actualiza la estructura existente sin borrar pedidos ni cambiar sus identificadores.</summary>
    public static class MigracionPostgres
    {
        public static void Ejecutar()
        {
            const string sql = @"
begin;
alter table platos add column if not exists precio numeric(12,2) not null default 0;
update platos set precio = case upper(opcion)
    when 'A' then 18000 when 'B' then 12000 when 'C' then 20000 when 'D' then 14000 else precio end
where precio = 0;
alter table pedidos add column if not exists precio_unitario numeric(12,2);
alter table pedidos add column if not exists grupo_id uuid;
update pedidos p set precio_unitario = coalesce(pl.precio, 0)
from platos pl where p.opcion = pl.opcion and p.precio_unitario is null;
update pedidos set precio_unitario = 0 where precio_unitario is null;
update pedidos set grupo_id = md5('pedido-' || id::text || '-' || clock_timestamp()::text)::uuid where grupo_id is null;
alter table pedidos alter column precio_unitario set default 0;
alter table pedidos alter column precio_unitario set not null;
create index if not exists ix_pedidos_grupo on pedidos(grupo_id);
commit;";
            using (NpgsqlConnection conexion = ConexionPostgres.Abrir())
            using (NpgsqlCommand comando = new NpgsqlCommand(sql, conexion))
                comando.ExecuteNonQuery();
        }
    }
}
