using DocumentProcessing.Api.Services;
using DocumentProcessing.Core.Errors;

namespace DocumentProcessing.Api.Endpoints;

public static class ConversionEndpoints
{
    public static IEndpointRouteBuilder MapConversionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder group = endpoints.MapGroup("/api/conversions")
            .WithTags("Document conversion");

        group.MapPost("/pdf", ConvertToPdfAsync)
            .Accepts<IFormFile>("multipart/form-data")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .DisableAntiforgery();

        return endpoints;
    }

    private static async Task<IResult> ConvertToPdfAsync(
        IFormFile? file,
        HttpContext context,
        DocumentConversionService conversionService,
        ILogger<DocumentConversionService> logger,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return Problem(
                StatusCodes.Status400BadRequest,
                "Dosya seçilmedi.",
                "EMPTY_FILE");
        }

        if (file.Length > conversionService.MaxUploadBytes)
        {
            return Problem(
                StatusCodes.Status413PayloadTooLarge,
                "Dosya boyutu izin verilen sınırı aşıyor.",
                "FILE_TOO_LARGE");
        }

        if (!conversionService.Supports(file.FileName))
        {
            return Problem(
                StatusCodes.Status415UnsupportedMediaType,
                "Bu dosya türü henüz desteklenmiyor.",
                ConversionErrorCodes.UnsupportedFormat);
        }

        try
        {
            await using Stream source = file.OpenReadStream();
            var conversion = await conversionService.ConvertToPdfAsync(
                source,
                file.FileName,
                file.Length,
                cancellationToken);

            if (!conversion.Execution.IsSuccess)
            {
                int statusCode = MapStatusCode(conversion.Execution.ErrorCode, conversion.Execution.Retryable);
                return Results.Problem(
                    statusCode: statusCode,
                    title: "Dosya dönüştürülemedi.",
                    detail: conversion.Execution.ErrorMessage,
                    extensions: new Dictionary<string, object?>
                    {
                        ["errorCode"] = conversion.Execution.ErrorCode,
                        ["retryable"] = conversion.Execution.Retryable,
                        ["failedStage"] = conversion.Execution.FailedStage
                    });
            }

            context.Response.Headers["X-Conversion-Job"] = conversion.JobId.ToString("N");
            context.Response.Headers["X-Conversion-Provider"] = conversion.Execution.Provider ?? "unknown";
            context.Response.OnCompleted(() =>
            {
                conversionService.CleanupOutput(conversion.JobId);
                return Task.CompletedTask;
            });

            return Results.File(
                conversion.OutputPath,
                contentType: "application/pdf",
                fileDownloadName: conversion.DownloadFileName,
                enableRangeProcessing: false);
        }
        catch (InvalidDataException exception)
        {
            return Problem(StatusCodes.Status413PayloadTooLarge, exception.Message, "FILE_TOO_LARGE");
        }
        catch (NotSupportedException exception)
        {
            return Problem(StatusCodes.Status415UnsupportedMediaType, exception.Message, ConversionErrorCodes.UnsupportedFormat);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unexpected API failure while converting {FileName}", Path.GetFileName(file.FileName));
            return Problem(
                StatusCodes.Status500InternalServerError,
                "Dönüşüm sırasında beklenmeyen bir hata oluştu.",
                ConversionErrorCodes.Unexpected);
        }
    }

    private static int MapStatusCode(string? errorCode, bool retryable) => errorCode switch
    {
        ConversionErrorCodes.InvalidRequest => StatusCodes.Status400BadRequest,
        ConversionErrorCodes.UnsupportedFormat or ConversionErrorCodes.EmbeddedFormatUnsupported =>
            StatusCodes.Status415UnsupportedMediaType,
        ConversionErrorCodes.ImageLimitExceeded or ConversionErrorCodes.ContainerLimitExceeded =>
            StatusCodes.Status413PayloadTooLarge,
        ConversionErrorCodes.SourceFileCorrupted or ConversionErrorCodes.SignedContentMissing =>
            StatusCodes.Status422UnprocessableEntity,
        _ when retryable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status422UnprocessableEntity
    };

    private static IResult Problem(int statusCode, string detail, string errorCode) =>
        Results.Problem(
            statusCode: statusCode,
            title: "Dönüşüm isteği kabul edilemedi.",
            detail: detail,
            extensions: new Dictionary<string, object?> { ["errorCode"] = errorCode });
}
