using System.ComponentModel.DataAnnotations;
using FnBook.API.Controllers;
using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Security;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using FnBook.Domain.Entities;
using FnBook.Infrastructure;
using FnBook.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();
var services = new ServiceCollection();
services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["ConnectionStrings:DefaultConnection"] = "Data Source=:memory:"
}).Build());
services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
using var scope = provider.CreateScope();
var sp = scope.ServiceProvider;
var db = sp.GetRequiredService<AppDbContext>();
await db.Database.MigrateAsync();
int assertions = await MigrationChecks.RunAsync();
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    assertions++;
}
async Task Throws<T>(Func<Task> action) where T : Exception
{
    try { await action(); }
    catch (T) { assertions++; return; }
    throw new Exception($"Expected {typeof(T).Name}");
}
var users = sp.GetRequiredService<IUserService>();
var hasher = sp.GetRequiredService<IPasswordHashService>();
var user = await users.CreateAsync(new CreateUserDto
{
    Name = "Teste", Email = "test@example.com", Password = "senha de teste"
});
var secondUser = await users.CreateAsync(new CreateUserDto
{
    Name = "Outro", Email = "other@example.com", Password = "senha de teste"
});
var stored = await db.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
var otherHash = await db.Users.AsNoTracking().Where(u => u.Id == secondUser.Id).Select(u => u.PasswordHash).SingleAsync();
Check(stored.PasswordHash != otherHash, "Equal passwords must have different salts");
Check(hasher.Verify(stored.PasswordHash, "senha de teste"), "Password verification");
Check(!hasher.Verify(stored.PasswordHash, "errada"), "Incorrect password rejected");
Check(!hasher.Verify("invalid hash", "senha de teste"), "Malformed hash rejected");
Check(!hasher.Verify(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("senha de teste")), "senha de teste"), "Legacy Base64 rejected");
await Throws<ValidationException>(() => users.CreateAsync(new CreateUserDto { Password = " " }));
Check(user.UserType == Roles.User, "Public registration always gets the default role");
var actor = new Actor(user.Id, IsAdmin: false);
var admin = new Actor(Guid.NewGuid(), IsAdmin: true);
var news = new News { Id = Guid.NewGuid(), Title = "Notícia", Text = "Texto" };
var other = new News { Id = Guid.NewGuid(), Title = "Outra", Text = "Texto" };
db.News.AddRange(news, other);
await db.SaveChangesAsync();
var comments = sp.GetRequiredService<ICommentService>();
var comment = await comments.CreateAsync(new CreateCommentDto { NewsId = news.Id, Text = "Comentário" }, actor);
Check(comment.UserId == user.Id, "Comment author comes from the actor");
var categoriesController = AsUser(ActivatorUtilities.CreateInstance<CategoriesController>(sp), admin);
var createdCategory = (CreatedAtActionResult)await categoriesController.Create(new CreateCategoryDto { Name = "Categoria de teste" });
var category = (CategoryResponseDto)createdCategory.Value!;
Check(createdCategory.StatusCode == 201 && category.Name == "Categoria de teste", "Category controller activation and creation");
Check(await categoriesController.GetById(category.Id) is OkObjectResult, "Category lookup");
Check(((IEnumerable<CategoryResponseDto>)((OkObjectResult)await categoriesController.GetAll()).Value!).Any(c => c.Id == category.Id), "Category listed");
var updatedCategory = (OkObjectResult)await categoriesController.Update(category.Id, new UpdateCategoryDto { Name = "Atualizada" });
Check(((CategoryResponseDto)updatedCategory.Value!).Name == "Atualizada", "Category update");
Check(await categoriesController.Delete(category.Id) is NoContentResult, "Category deletion");
Check(await categoriesController.GetById(category.Id) is NotFoundResult, "Deleted category unavailable");

var newsLikesController = AsUser(ActivatorUtilities.CreateInstance<NewsLikesController>(sp), actor);
var newsLikeDto = new CreateNewsLikeDto { NewsId = news.Id };
Check(await newsLikesController.Create(newsLikeDto) is CreatedAtActionResult, "News like controller activation and creation");
Check(((IEnumerable<NewsLikeResponseDto>)((OkObjectResult)await newsLikesController.GetByNews(news.Id)).Value!).Single().UserId == user.Id, "News like persisted and listed");
Check(await newsLikesController.Create(newsLikeDto) is ConflictObjectResult, "Duplicate news like gives 409");
Check(await newsLikesController.Delete(news.Id, user.Id) is NoContentResult, "News like deletion");
Check(await newsLikesController.Delete(news.Id, user.Id) is NotFoundResult, "Missing news like gives 404");

var commentLikesController = AsUser(ActivatorUtilities.CreateInstance<CommentLikesController>(sp), actor);
var commentLikeDto = new CreateCommentLikeDto { CommentId = comment.Id };
Check(await commentLikesController.Create(commentLikeDto) is CreatedAtActionResult, "Comment like controller activation and creation");
Check(((IEnumerable<CommentLikeResponseDto>)((OkObjectResult)await commentLikesController.GetByComment(comment.Id)).Value!).Single().UserId == user.Id, "Comment like persisted and listed");
Check(await commentLikesController.Create(commentLikeDto) is ConflictObjectResult, "Duplicate comment like gives 409");
Check(await commentLikesController.Delete(comment.Id, user.Id) is NoContentResult, "Comment like deletion");
Check(await commentLikesController.Delete(comment.Id, user.Id) is NotFoundResult, "Missing comment like gives 404");

var controller = AsUser(new CommentsController(comments), actor);
db.ChangeTracker.Clear();
Check((await comments.GetByIdAsync(comment.Id))?.Text == "Comentário", "New comment immediately available by ID");
Check((await comments.GetAllAsync()).Any(c => c.Id == comment.Id), "New comment immediately listed");
await Throws<ForbiddenAccessException>(() => comments.UpdateAsync(comment.Id, new UpdateCommentDto { Text = "Alheio" }, new Actor(secondUser.Id, false)));
var edited = await comments.UpdateAsync(comment.Id, new UpdateCommentDto { Text = "Editado" }, actor);
Check(edited?.Text == "Editado" && edited.Date == comment.Date && edited.UserId == user.Id, "Editing preserves creation date and author");
db.ChangeTracker.Clear();
Check((await comments.GetByIdAsync(comment.Id))?.Text == "Editado", "Edited comment immediately available");
Check(await controller.GetById(Guid.NewGuid()) is NotFoundResult, "Missing comment gives 404");

var reports = sp.GetRequiredService<ICommentReportService>();
var reportDto = new CreateCommentReportDto { CommentId = comment.Id, Reason = "Ofensa" };
var reportController = AsUser(new CommentReportsController(reports), actor);
await Throws<ArgumentException>(() => reportController.Create(reportDto with { CommentId = Guid.NewGuid() }));
await Throws<ValidationException>(() => reports.CreateAsync(reportDto with { Reason = " " }, actor));
var report = await reports.CreateAsync(reportDto, actor);
Check(report.UserId == user.Id, "Reporter comes from the actor");
Check((await reports.GetByCommentIdAsync(comment.Id)).Single().Id == report.Id, "Reports by comment");
var updatedReport = await reports.UpdateAsync(report.Id, new UpdateCommentReportDto { Reason = "Spam" });
Check(updatedReport?.Reason == "Spam" && updatedReport.Date == report.Date, "Report update preserves date");
Check(await reports.UpdateAsync(Guid.NewGuid(), new UpdateCommentReportDto()) is null, "Missing report update");

var notifications = sp.GetRequiredService<INotificationService>();
var notificationDto = new CreateNotificationDto { UserId = user.Id, CommentId = comment.Id, Type = "resposta", Quantity = 2 };
await Throws<ArgumentException>(() => notifications.CreateAsync(notificationDto with { UserId = Guid.NewGuid() }));
await Throws<ValidationException>(() => notifications.CreateAsync(notificationDto with { Quantity = 0 }));
var notification = await notifications.CreateAsync(notificationDto);
Check(!notification.IsRead && (await notifications.GetByUserIdAsync(user.Id, actor)).Count() == 1, "Unread notification by user");
Check(!(await notifications.GetByUserIdAsync(secondUser.Id, admin)).Any(), "Notification user filter");
await Throws<ForbiddenAccessException>(() => notifications.MarkAsReadAsync(notification.Id, new Actor(secondUser.Id, false)));
Check((await notifications.MarkAsReadAsync(notification.Id, actor))?.IsRead == true, "Mark notification read");
var updatedNotification = await notifications.UpdateAsync(notification.Id, new UpdateNotificationDto { UserId = user.Id, CommentId = comment.Id, Type = "curtida", Quantity = 3 });
Check(updatedNotification?.Quantity == 3 && updatedNotification.Type == "curtida", "Notification update");
Check(await AsUser(new NotificationsController(notifications), actor).MarkAsRead(Guid.NewGuid()) is NotFoundResult, "Missing notification gives 404");

var sources = sp.GetRequiredService<IConsultedSourceService>();
var sourceDto = new CreateConsultedSourceDto { NewsId = news.Id, Url = "https://example.com/noticia", Summary = "Resumo" };
await Throws<ArgumentException>(() => sources.CreateAsync(sourceDto with { NewsId = Guid.NewGuid() }));
await Throws<ArgumentException>(() => sources.CreateAsync(sourceDto with { Url = "ftp://example.com/file" }));
await Throws<ValidationException>(() => sources.CreateAsync(sourceDto with { Url = "not a URL" }));
var source = await sources.CreateAsync(sourceDto);
Check((await sources.GetByNewsIdAsync(news.Id)).Single().Id == source.Id, "Sources by news");
var updatedSource = await sources.UpdateAsync(source.Id, new UpdateConsultedSourceDto { NewsId = other.Id, Url = "https://example.com/outra", Summary = "Atualizado" });
Check(updatedSource?.Summary == "Atualizado" && !(await sources.GetByNewsIdAsync(news.Id)).Any(), "Source update and news filter");

var similar = sp.GetRequiredService<ISimilarNewsService>();
var similarDto = new CreateSimilarNewsDto { NewsId = news.Id, SimilarNewsId = other.Id, Similarity = 0.85m };
var similarController = AsUser(new SimilarNewsController(similar), admin);
await Throws<ArgumentException>(() => similarController.Create(similarDto with { SimilarNewsId = news.Id }));
await Throws<ArgumentException>(() => similar.CreateAsync(similarDto with { SimilarNewsId = Guid.NewGuid() }));
await Throws<ValidationException>(() => similar.CreateAsync(similarDto with { Similarity = 1.01m }));
await Throws<ValidationException>(() => similar.CreateAsync(similarDto with { Similarity = -0.1m }));
Check(await similarController.Create(similarDto) is CreatedAtActionResult, "Similar news creation gives 201");
Check(await similarController.Create(similarDto) is ConflictObjectResult, "Duplicate pair gives 409");
Check((await similar.GetByNewsIdAsync(news.Id)).Single().Similarity == 0.85m, "Similarity persisted");
Check((await similar.UpdateAsync(news.Id, other.Id, new UpdateSimilarNewsDto { Similarity = 0.5m }))?.Similarity == 0.5m, "Similarity update");
Check(await similarController.GetById(Guid.NewGuid(), other.Id) is NotFoundResult, "Missing pair gives 404");

db.ChangeTracker.Clear();
Check((await notifications.GetByIdAsync(notification.Id, actor))?.Quantity == 3, "Notification persisted");
Check((await reports.GetByIdAsync(report.Id))?.Reason == "Spam", "Report persisted");
Check((await sources.GetByIdAsync(source.Id))?.NewsId == other.Id, "Source persisted");
Check(await reports.DeleteAsync(report.Id) && !await reports.DeleteAsync(report.Id), "Report deletion and missing record");
Check(await notifications.DeleteAsync(notification.Id) && !await notifications.DeleteAsync(notification.Id), "Notification deletion and missing record");
Check(await sources.DeleteAsync(source.Id) && !await sources.DeleteAsync(source.Id), "Source deletion and missing record");
Check(await similar.DeleteAsync(news.Id, other.Id) && !await similar.DeleteAsync(news.Id, other.Id), "Composite key deletion and missing record");
await reports.CreateAsync(reportDto, actor);
await notifications.CreateAsync(notificationDto);
Check(await controller.Delete(comment.Id) is NoContentResult, "Comment deletion gives 204");
db.ChangeTracker.Clear();
Check(await controller.GetById(comment.Id) is NotFoundResult, "Deleted comment unavailable");
Check(!(await comments.GetAllAsync()).Any(c => c.Id == comment.Id), "Deleted comment no longer listed");
Check(!(await reports.GetByCommentIdAsync(comment.Id)).Any(), "Comment reports deleted in cascade");
Check(!(await notifications.GetByUserIdAsync(user.Id, actor)).Any(), "Comment notifications deleted in cascade");
Check(await controller.Delete(comment.Id) is NotFoundResult, "Deleting missing comment gives 404");
db.SimilarNews.Add(new SimilarNews { NewsId = news.Id, SimilarNewsId = Guid.NewGuid(), Similarity = 0.5m, Date = DateTime.UtcNow });
await Throws<DbUpdateException>(() => db.SaveChangesAsync());
db.ChangeTracker.Clear();
var newsService = sp.GetRequiredService<INewsService>();
var replier = new Actor(secondUser.Id, IsAdmin: false);
Check(await newsService.RegisterViewAsync(news.Id, actor) == 1, "View increments in the database");
Check(await newsService.RegisterViewAsync(news.Id, actor) == 1, "Same user counts one view");
Check(await newsService.RegisterViewAsync(news.Id, replier) == 2, "Another user counts another view");
Check(await newsService.RegisterShareAsync(news.Id, actor) == 1 && await newsService.RegisterShareAsync(news.Id, actor) == 1, "Same user counts one share");
Check(await newsService.RegisterViewAsync(Guid.NewGuid(), actor) is null, "Counter of missing news");
Check(await db.NewsInteractions.CountAsync(i => i.NewsId == news.Id && i.Type == NewsInteractionTypes.View) == 2, "One stored view per user");
var root = await comments.CreateAsync(new CreateCommentDto { NewsId = news.Id, Text = "Raiz" }, actor);
await comments.CreateAsync(new CreateCommentDto { NewsId = news.Id, ParentCommentId = root.Id, Text = "Resposta" }, replier);
await comments.CreateAsync(new CreateCommentDto { NewsId = news.Id, ParentCommentId = root.Id, Text = "Outra" }, replier);
await comments.CreateAsync(new CreateCommentDto { NewsId = news.Id, ParentCommentId = root.Id, Text = "Própria" }, actor);
await sp.GetRequiredService<ICommentLikeService>().CreateAsync(new CreateCommentLikeDto { CommentId = root.Id }, replier);
var inbox = (await notifications.GetByUserIdAsync(user.Id, actor)).ToList();
Check(inbox.Count == 2, "Replies and likes from others notify the author once per type");
Check(inbox.Single(n => n.Type == NotificationTypes.Reply).Quantity == 2, "Unread replies are grouped");
Check(inbox.Single(n => n.Type == NotificationTypes.Like).CommentId == root.Id, "Like notification points to the liked comment");
await Throws<ForbiddenAccessException>(() => notifications.MarkAllAsReadAsync(user.Id, replier));
Check(await notifications.MarkAllAsReadAsync(user.Id, actor) == 2, "Mark all as read updates every unread notification");
Check((await notifications.GetByUserIdAsync(user.Id, actor)).All(n => n.IsRead), "Notifications read");
await Throws<ArgumentException>(() => comments.CreateAsync(new CreateCommentDto { NewsId = other.Id, ParentCommentId = root.Id, Text = "X" }, actor));
await Throws<ArgumentException>(() => comments.CreateAsync(new CreateCommentDto { NewsId = Guid.NewGuid(), Text = "X" }, actor));
await sp.GetRequiredService<INewsLikeService>().CreateAsync(new CreateNewsLikeDto { NewsId = news.Id }, actor);
var counts = await sp.GetRequiredService<ILikeCountService>().GetAsync([other.Id, news.Id], [root.Id, Guid.NewGuid()]);
Check(counts.NewsCounts.SequenceEqual([0, 1]) && counts.CommentCounts.SequenceEqual([1, 0]), "Like counts follow the requested order");
Console.WriteLine($"Passed {assertions} integration assertions (SQLite, services, controllers and password hashing).");

static T AsUser<T>(T controller, Actor actor) where T : ControllerBase
{
    var claims = new List<Claim> { new(FnBookClaims.UserId, actor.UserId.ToString()) };
    if (actor.IsAdmin)
        claims.Add(new Claim(FnBookClaims.Role, Roles.Admin));
    controller.ControllerContext = new ControllerContext
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test", FnBookClaims.Name, FnBookClaims.Role))
        }
    };
    return controller;
}
