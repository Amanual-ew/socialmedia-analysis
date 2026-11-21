namespace SocialAnalytics.Api.Models;

public enum Platform
{
    Instagram,
    TikTok,
    Facebook
}

public enum PostType
{
    Image,
    Video,
    Reel,
    Story,
    Carousel,
    Text,
    Other
}

public enum UploadStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}

public enum UserRole
{
    Manager,
    Admin
}
