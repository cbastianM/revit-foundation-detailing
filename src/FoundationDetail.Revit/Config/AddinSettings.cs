using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace FoundationDetail.Revit.Config
{
    /// <summary>
    /// Ajustes en FoundationDetail.settings.json (junto a la DLL). Si el archivo no existe se usan los valores por defecto.
    /// </summary>
    internal sealed class AddinSettings
    {
        private const string FileName = "FoundationDetail.settings.json";
        private const string BaseFamilyFileName = "M_Footing-Rectangular.rfa";

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        /// <summary>
        /// Familia base (.rfa). Relativa a la carpeta del add-in (p. ej. "Families/M_Footing-Rectangular.rfa")
        /// o absoluta. Vacía = buscar en la biblioteca de Revit.
        /// </summary>
        public string BaseFamilyPath { get; set; }

        /// <summary>Carpeta instalada del add-in; base para resolver rutas relativas.</summary>
        public string AddinFolder { get; private set; }

        /// <summary>Carpeta donde se guardan las familias generadas. Vacía = Documentos\FoundationDetail\Families.</summary>
        public string OutputFolder { get; set; }

        /// <summary>Nombres de parámetros de dimensión que se buscan en la familia base, por rol.</summary>
        public Dictionary<string, List<string>> ParameterNames { get; set; } = DefaultParameterNames();

        public static AddinSettings Load(string addinFolder)
        {
            string path = Path.Combine(addinFolder, FileName);
            AddinSettings settings = new AddinSettings();

            if (File.Exists(path))
            {
                using (FileStream stream = File.OpenRead(path))
                {
                    settings = JsonSerializer.Deserialize<AddinSettings>(stream, Options) ?? new AddinSettings();
                }
            }

            settings.AddinFolder = addinFolder;
            return settings;
        }

        public IReadOnlyList<string> NamesFor(string role)
        {
            if (ParameterNames != null && ParameterNames.TryGetValue(role, out List<string> names))
                return names;
            return new List<string>();
        }

        public string ResolveBaseFamily(string revitVersion)
        {
            if (!string.IsNullOrWhiteSpace(BaseFamilyPath))
            {
                string configured = Path.IsPathRooted(BaseFamilyPath)
                    ? BaseFamilyPath
                    : Path.Combine(AddinFolder ?? string.Empty, BaseFamilyPath);

                if (File.Exists(configured))
                    return configured;
                throw new FileNotFoundException("No se encuentra la familia base configurada en baseFamilyPath.", configured);
            }

            string libraries = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Autodesk", "RVT " + revitVersion, "Libraries");

            if (Directory.Exists(libraries))
            {
                foreach (string file in Directory.EnumerateFiles(libraries, BaseFamilyFileName, SearchOption.AllDirectories))
                    return file;
            }

            throw new FileNotFoundException(
                $"No se encontró '{BaseFamilyFileName}' en la biblioteca de Revit. Indica la ruta en baseFamilyPath de {FileName}.",
                BaseFamilyFileName);
        }

        public string ResolveOutputFolder()
        {
            string folder = string.IsNullOrWhiteSpace(OutputFolder)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "FoundationDetail", "Families")
                : OutputFolder;

            Directory.CreateDirectory(folder);
            return folder;
        }

        private static Dictionary<string, List<string>> DefaultParameterNames() =>
            new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Width"] = new List<string> { "Width", "Ancho" },
                ["Length"] = new List<string> { "Length", "Largo" },
                ["Thickness"] = new List<string> { "Foundation Thickness", "Foundation_Thickness", "Thickness", "Espesor" },
            };
    }
}
