namespace BiometricIdentity.Api.Options;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";
    public string UploadRoot { get; set; } = "storage/uploads";
}
