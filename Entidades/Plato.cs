namespace Entidades
{
    public class Plato
    {
        public Plato(string opcion, string nombre, int minutos, decimal precio = 0m)
        {
            Opcion = opcion;
            Nombre = nombre;
            Minutos = minutos;
            Precio = precio;
        }

        public string Opcion { get; }
        public string Nombre { get; }
        public int Minutos { get; }
        public decimal Precio { get; }
    }
}
