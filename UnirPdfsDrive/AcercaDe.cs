using System;

namespace MergePDF
{
    /// <summary>
    /// Textos de "Acerca de" y de la ayuda. La versión sale del ensamblado (Properties/AssemblyInfo.cs),
    /// que es el único lugar donde se escribe.
    /// </summary>
    public static class AcercaDe
    {
        public const string NombreApp = "Unir-PDFs-Drive";
        public const string Autor = "Gurizzo";
        public const string UrlPortfolio = "https://gurizzo.github.io/Portfolio/";
        public const string UrlRepo = "https://github.com/Gurizzo/Unir-PDFs-Drive";

        /// <summary>La versión instalada, tal como la da el ensamblado (por ejemplo 1.0.1.0).</summary>
        public static Version VersionInstalada => typeof(AcercaDe).Assembly.GetName().Version;

        /// <summary>"1.0.1": sin la revisión si es 0.</summary>
        public static string VersionCorta(Version version) =>
            version.Revision > 0 ? version.ToString(4) : version.ToString(3);

        public static string LineaDeInicio =>
            NombreApp + " v" + VersionCorta(VersionInstalada) + " (--acerca: autor, licencia y créditos; --ayuda: opciones)";

        // Sin rayas largas ni comillas tipográficas: la consola de Windows usa la página de códigos 850.
        public static string Texto =>
            NombreApp + " v" + VersionCorta(VersionInstalada) + Environment.NewLine +
            "Une en un solo PDF por mes los comprobantes que se dejan en una carpeta." + Environment.NewLine +
            Environment.NewLine +
            "Autor: " + Autor + Environment.NewLine +
            "Portfolio: " + UrlPortfolio + Environment.NewLine +
            "Código fuente: " + UrlRepo + Environment.NewLine +
            "Licencia: GNU AGPL v3.0 (archivo LICENSE). Se entrega sin ninguna garantía." + Environment.NewLine +
            Environment.NewLine +
            "Créditos (software de terceros que va con la app):" + Environment.NewLine +
            "- iTextSharp 5.5.13.4, de iText Group NV. Licencia GNU AGPL v3.0. Lee y une los PDF." + Environment.NewLine +
            "  https://www.nuget.org/packages/iTextSharp/5.5.13.4" + Environment.NewLine +
            "- BouncyCastle.Cryptography 2.7.0, de The Legion of the Bouncy Castle Inc. Licencia MIT." + Environment.NewLine +
            "  La usa iTextSharp. https://www.bouncycastle.org/" + Environment.NewLine +
            "El ícono es un diseño propio. Los textos completos de las licencias están en LICENSE" + Environment.NewLine +
            "y THIRD-PARTY-NOTICES.txt, junto al programa." + Environment.NewLine +
            Environment.NewLine +
            "Aviso de versión nueva: al iniciar, como mucho una vez por día, consulta el último Release" + Environment.NewLine +
            "en GitHub, sin mandar datos tuyos ni de tus archivos, y si hay uno más nuevo muestra el enlace." + Environment.NewLine +
            "No descarga ni instala nada. Se apaga con AvisarVersionNueva=false en UnirPdfsDrive.exe.config.";

        public static string Ayuda =>
            "Uso: UnirPdfsDrive.exe [opción]" + Environment.NewLine +
            Environment.NewLine +
            "Sin opciones une los PDF de la carpeta configurada en UnirPdfsDrive.exe.config." + Environment.NewLine +
            "  --acerca   Muestra la versión, el autor, la licencia y los créditos." + Environment.NewLine +
            "  --ayuda    Muestra esta ayuda (también -h o /?).";
    }
}
