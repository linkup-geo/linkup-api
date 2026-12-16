namespace Application.Common.Interfaces;

public interface IImageValidator
{
    bool IsValidImage(Stream fileStream);
}
