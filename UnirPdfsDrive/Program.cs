using System;
using System.Configuration;
using System.Threading.Tasks;

namespace MergePDF
{
    class Program
    {
        // Códigos de salida: 0 = todo bien, 1 = terminó pero salteó archivos, 2 = error (no se borró nada).
        static int Main(string[] args)
        {
            if (args.Length > 0)
                return AtenderOpcion(args);

            Console.WriteLine(AcercaDe.LineaDeInicio);
            // La consulta de versión corre aparte mientras se unen los PDF: no frena el trabajo.
            Task<AvisoDeVersion> busquedaDeVersion = IniciarBusquedaDeVersion();
            int codigo = UnirComprobantes();
            MostrarAvisoDeVersion(busquedaDeVersion);
            return codigo;
        }

        private static int AtenderOpcion(string[] args)
        {
            string opcion = args[0].Trim().ToLowerInvariant();
            if (args.Length == 1 && opcion == "--acerca")
            {
                Console.WriteLine(AcercaDe.Texto);
                return 0;
            }
            if (args.Length == 1 && (opcion == "--ayuda" || opcion == "-h" || opcion == "/?"))
            {
                Console.WriteLine(AcercaDe.Ayuda);
                return 0;
            }
            // Una opción desconocida no une nada: unir borra los PDF de entrada.
            Console.Error.WriteLine("Opción desconocida: " + string.Join(" ", args) + ". No se unió ni se borró nada.");
            Console.Error.WriteLine(AcercaDe.Ayuda);
            return 2;
        }

        private static Task<AvisoDeVersion> IniciarBusquedaDeVersion()
        {
            try
            {
                if (string.Equals(ConfigurationManager.AppSettings["AvisarVersionNueva"], "false", StringComparison.OrdinalIgnoreCase))
                    return null;
                Version instalada = AcercaDe.VersionInstalada;
                string archivoEstado = Actualizaciones.ArchivoEstadoPorDefecto;
                return Task.Run(() => Actualizaciones.BuscarAsync(instalada, DateTime.Today, archivoEstado,
                    () => Actualizaciones.ConsultarAsync()));
            }
            catch
            {
                return null; // el aviso es opcional
            }
        }

        private static void MostrarAvisoDeVersion(Task<AvisoDeVersion> busqueda)
        {
            if (busqueda == null) return;
            try
            {
                // Como mucho un poco más que la espera de la consulta, por si la unión fue más rápida que la red.
                if (busqueda.Wait(Actualizaciones.EsperaMaxima + TimeSpan.FromSeconds(1)) && busqueda.Result != null)
                    Console.WriteLine("Hay una versión nueva (" + busqueda.Result.Etiqueta + "): " + busqueda.Result.Pagina);
            }
            catch
            {
                // sin aviso
            }
        }

        private static int UnirComprobantes()
        {
            string carpetaEntrada = ConfigurationManager.AppSettings["DirectorioDeCreacion"];
            string carpetaSalida = ConfigurationManager.AppSettings["DirectorioDeSalida"];

            if (string.IsNullOrWhiteSpace(carpetaEntrada) || string.IsNullOrWhiteSpace(carpetaSalida))
            {
                Console.Error.WriteLine("Falta configurar DirectorioDeCreacion o DirectorioDeSalida en UnirPdfsDrive.exe.config.");
                return 2;
            }

            ResultadoDeUnion resultado;
            try
            {
                resultado = new UnidorDePdfs().Unir(carpetaEntrada, carpetaSalida, DateTime.Now);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Error inesperado: " + ex.Message + ". No se borró ningún archivo de entrada.");
                return 2;
            }

            foreach (string aviso in resultado.Avisos)
                Console.WriteLine("Aviso: " + aviso);

            if (resultado.HuboError)
            {
                Console.Error.WriteLine("Error: " + resultado.Error);
                return 2;
            }

            if (resultado.SeCreoOActualizo)
                Console.WriteLine("Listo: " + resultado.RutaPdfDelMes + " (" + resultado.PaginasTotales + " páginas). Archivos unidos (" +
                                  resultado.ArchivosUnidos.Count + "): " + string.Join(", ", resultado.ArchivosUnidos));

            bool salteoArchivos = resultado.Avisos.Exists(a => a.StartsWith("Se salteó") || a.Contains("no se pudo borrar"));
            return salteoArchivos ? 1 : 0;
        }
    }
}
