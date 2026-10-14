namespace GiveAid.Web.ViewModels;

/// <summary>Data for the generic error page.</summary>
public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
