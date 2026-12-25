/// <summary>The unit the speed dials are painted in: km/h, or mph (the second picture of each car; the option of the mod chooses).</summary>
public static class Unit
{
    public static bool Mph;
    /// <summary>Only the pictures of the gauges are wanted: nothing else is painted or written.</summary>
    public static bool Only;
    public static int Of(int kmh, int mph) { return Mph ? mph : kmh; }
    public static string Name { get { return Mph ? "MPH" : "KM/H"; } }
    public static string File(string f) { return Mph ? f.Replace("_dash.png", "_dash_mph.png") : f; }
}