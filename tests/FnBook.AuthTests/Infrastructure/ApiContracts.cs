namespace FnBook.AuthTests.Infrastructure;

public static class ApiRoutes
{
    public const string Login = "/api/Auth/login";
    public const string Me = "/api/Auth/me";
    public const string Users = "/api/Users";
    public const string News = "/api/News";
    public const string Comments = "/api/Comments";
    public const string Categories = "/api/Categories";
    public const string Ufs = "/api/Ufs";
    public const string NewsLikes = "/api/news-likes";
    public const string CommentLikes = "/api/comment-likes";
    public const string LikeCounts = "/api/like-counts";
    public const string Notifications = "/api/Notifications";

    public static string User(Guid id) => $"{Users}/{id}";
    public static string Comment(Guid id) => $"{Comments}/{id}";
    public static string NewsItem(Guid id) => $"{News}/{id}";
    public static string NewsVerification(Guid id) => $"{News}/{id}/verification";
    public static string NewsViews(Guid id) => $"{News}/{id}/views";
    public static string NewsShares(Guid id) => $"{News}/{id}/shares";
    public static string NotificationsOf(Guid userId) => $"{Notifications}/by-user/{userId}";
    public static string ReadAllNotificationsOf(Guid userId) => $"{NotificationsOf(userId)}/read";
}

public record RegisterRequest(
    string Name,
    string Email,
    string Password,
    string UserType = "usuario",
    string? ProfilePicture = null,
    Guid? StateId = null);

public record LoginRequest(string Email, string Password);

public record UserView(
    Guid Id,
    string Name,
    string Email,
    string? ProfilePicture,
    Guid? StateId,
    string UserType,
    int ContributorScore,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateOnly? BirthDate = null);

public record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    UserView User);

public record MeResponse(Guid Id, string Name, string Email, string UserType);

public record ErrorResponse(string Error);

public record NewsView(Guid Id, string Title, string Text, Guid? CreatedBy);

public record NewsVerificationView(Guid Id, string Title, string Text, Guid? CreatedBy,
    bool IsVerified, bool? FinalTruth, Guid? VerifiedBy, DateTime? VerificationDate);

public record CommentView(Guid Id, Guid UserId, Guid NewsId, Guid? ParentCommentId, string Text, DateTime Date);

public record NewsLikeView(Guid UserId, Guid NewsId);

public record NewsCountersView(Guid Id, int Views, int Shares);

public record NotificationView(Guid Id, Guid UserId, Guid CommentId, string Type, int Quantity, bool IsRead);

public record LikeCountsView(int[] NewsCounts, int[] CommentCounts);
