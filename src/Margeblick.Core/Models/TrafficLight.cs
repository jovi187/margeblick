namespace Margeblick.Core.Models;

/// <summary>Ampelstatus einer Baustelle im Verhältnis Budget zu Gesamtkosten.</summary>
public enum TrafficLight
{
    /// <summary>Kostenquote ≤ 80 % – im Budget.</summary>
    Green,

    /// <summary>Kostenquote &gt; 80 % bis ≤ 100 % – Budget fast verbraucht.</summary>
    Yellow,

    /// <summary>Kostenquote &gt; 100 % – über Budget.</summary>
    Red
}
