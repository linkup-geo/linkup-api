using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Constants;
using FluentValidation;
using Mediator;

namespace Application.Features.Posts;

/// <summary>Permits for uploading photos straight to the image storage, to be attached to a post afterwards.</summary>
public sealed record RequestPhotoUploadsCommand(int Count) : IRequest<Result<IReadOnlyList<ImageUploadPermit>>>;

public sealed class RequestPhotoUploadsValidator : AbstractValidator<RequestPhotoUploadsCommand>
{
    public RequestPhotoUploadsValidator() => RuleFor(x => x.Count).InclusiveBetween(1, PostConstants.MaxPhotosPerPost);
}

public sealed class RequestPhotoUploadsHandler(IImageStorage storage)
    : IRequestHandler<RequestPhotoUploadsCommand, Result<IReadOnlyList<ImageUploadPermit>>>
{
    public ValueTask<Result<IReadOnlyList<ImageUploadPermit>>> Handle(
        RequestPhotoUploadsCommand request, CancellationToken ct) =>
        ValueTask.FromResult(Result.Success(storage.CreateUploadPermits(request.Count)));
}
