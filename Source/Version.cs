using System.Reflection;
[assembly: AssemblyVersion(GridVersion.Number)]
[assembly: AssemblyFileVersion(GridVersion.Number + ".0")]
[assembly: AssemblyInformationalVersion(GridVersion.Display)]
internal static class GridVersion {
 internal const string Number = "2.0.0";
 internal const string Display = Number;
 internal const string Title = "AJ GRIDS v" + Display;
}
