namespace Application.Common.Ai;

/// <summary>Shared banding for every AI-assisted risk score.</summary>
public static class AiRiskLevel
{
    public static string FromScore(int score) => score switch
    {
        >= 75 => "Critical",
        >= 50 => "High",
        >= 25 => "Medium",
        _ => "Low"
    };
}
