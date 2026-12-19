using Portfolio.Application.PdfToolkit.Commands;

namespace Portfolio.Application.PdfToolkit;

public abstract record PdfOperationWorkItem(Guid JobId);

public sealed record MergePdfWorkItem(Guid JobId, MergePdfCommand Command) : PdfOperationWorkItem(JobId);

public sealed record SplitPdfWorkItem(Guid JobId, SplitPdfCommand Command) : PdfOperationWorkItem(JobId);

public sealed record CompressPdfWorkItem(Guid JobId, CompressPdfCommand Command) : PdfOperationWorkItem(JobId);

public sealed record OrganizePdfWorkItem(Guid JobId, OrganizePdfCommand Command) : PdfOperationWorkItem(JobId);
