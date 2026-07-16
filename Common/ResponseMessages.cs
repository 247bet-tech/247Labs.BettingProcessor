namespace ServiceTemplate.Common;

public static class ResponseMessages
{
    public const string Success = "Successful";
    public const string Created = "Created";
    public const string ValidationFailed = "Validation failed.";

    // Add one nested static class per feature as it's built, mirroring the
    // Feature/<Name> folder. Keeps user-facing strings out of handlers.
    public static class Example
    {
        public const string NotFound = "Example not found.";
        public const string Created = "Example created.";
        public const string Updated = "Example updated.";
        public const string Deleted = "Example deleted.";

        public static string AlreadyExists(string name) => $"An example named '{name}' already exists.";
    }
}
