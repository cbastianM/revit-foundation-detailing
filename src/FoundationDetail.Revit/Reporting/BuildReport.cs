using System.Collections.Generic;

namespace FoundationDetail.Revit.Reporting
{
    /// <summary>Acumula lo que pasa durante la generación para mostrarlo al final.</summary>
    internal sealed class BuildReport
    {
        private readonly List<string> _info = new List<string>();
        private readonly List<string> _warnings = new List<string>();
        private readonly List<string> _errors = new List<string>();

        public IReadOnlyList<string> Info => _info;
        public IReadOnlyList<string> Warnings => _warnings;
        public IReadOnlyList<string> Errors => _errors;

        public int Placed { get; set; }

        public void AddInfo(string message) => _info.Add(message);

        public void AddWarning(string message) => _warnings.Add(message);

        public void AddError(string message) => _errors.Add(message);
    }
}
