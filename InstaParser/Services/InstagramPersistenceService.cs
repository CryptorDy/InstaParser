using AutoMapper;
using System.Text.Json;
using InstaParser.Data;
using InstaParser.Data.Entities;
using InstaParser.Models;
using Microsoft.EntityFrameworkCore;

namespace InstaParser.Services;

public interface IInstagramPersistenceService
{
    Task SaveUserDataAsync(InstagramUser userData);
}

public class InstagramPersistenceService : IInstagramPersistenceService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<InstagramPersistenceService> _logger;
    private readonly IMapper _mapper;

    public InstagramPersistenceService(IServiceScopeFactory scopeFactory, ILogger<InstagramPersistenceService> logger, IMapper mapper)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _mapper = mapper;
    }

    public async Task SaveUserDataAsync(InstagramUser user)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        try
        {
            var existingUser = await dbContext.InstagramUsers
                .Include(u => u.Posts)
                .Include(u => u.RelatedProfiles)
                .Include(u => u.ExternalUrls)
                .FirstOrDefaultAsync(u => u.Id == user.Id);

            if (existingUser != null)
            {
                await UpdateExistingUser(user, existingUser, dbContext);
            }
            else
            {
                await CreateNewUser(user, dbContext);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при сохранении данных для пользователя {Username}", user.Username);
        }
    }

    private async Task CreateNewUser(InstagramUser user, ApplicationDbContext dbContext)
    {
        var userEntity = _mapper.Map<InstagramUserEntity>(user);
        
        userEntity.BusinessCategoryName ??= string.Empty;
        
        // Объединяем посты и IGTV, удаляя возможные дубликаты по Id
        var allPosts = (user.LatestPosts ?? new List<InstagramPost>())
            .Concat(user.LatestIgtvVideos ?? new List<InstagramPost>())
            .GroupBy(p => p.Id)
            .Select(g => g.First());
            
        var allNewPostIds = allPosts.Select(p => p.Id).ToList();
        
        if (allNewPostIds.Any())
        {
            var existingPostIds = await dbContext.InstagramPosts
                .AsNoTracking()
                .Where(p => allNewPostIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync();
            
            // Маппим дочерние коллекции для нового пользователя, исключая уже существующие посты
            userEntity.Posts = allPosts
                .Where(p => !existingPostIds.Contains(p.Id))
                .Select(p => _mapper.Map<InstagramPostEntity>(p)).ToList();
                
            if (existingPostIds.Any())
            {
                _logger.LogInformation("Исключено {ExistingPostsCount} уже существующих постов из {TotalPostsCount} для пользователя {Username}.", 
                    existingPostIds.Count, allNewPostIds.Count, user.Username);
            }
        }
        else
        {
            userEntity.Posts = new List<InstagramPostEntity>();
        }
            
        userEntity.RelatedProfiles = (user.RelatedProfiles ?? new List<RelatedProfile>())
            .Select(rp => _mapper.Map<RelatedProfileEntity>(rp)).ToList();
        userEntity.ExternalUrls = (user.ExternalUrls ?? new List<ExternalUrl>())
            .Select(eu => _mapper.Map<ExternalUrlEntity>(eu)).ToList();
            
        dbContext.InstagramUsers.Add(userEntity);
        await dbContext.SaveChangesAsync();
        
        _logger.LogInformation("Пользователь {Username} и его данные успешно сохранены.", user.Username);
    }

    private async Task UpdateExistingUser(InstagramUser user, InstagramUserEntity existingUser, ApplicationDbContext dbContext)
    {
        _logger.LogInformation("Пользователь {Username} уже существует. Обновление данных...", user.Username);

        // Обновляем скалярные свойства пользователя
        _mapper.Map(user, existingUser);
        
        existingUser.BusinessCategoryName ??= string.Empty;

        // --- Обработка дубликатов для дочерних коллекций ---

        // 1. Посты - проверяем глобальное существование в базе данных
        var existingPostIds = existingUser.Posts.Select(p => p.Id).ToHashSet();
        
        // Объединяем посты и IGTV, удаляя возможные дубликаты по Id
        var allPosts = (user.LatestPosts ?? new List<InstagramPost>())
            .Concat(user.LatestIgtvVideos ?? new List<InstagramPost>())
            .GroupBy(p => p.Id)
            .Select(g => g.First());

        var allNewPostIds = allPosts.Select(p => p.Id).ToList();
        
        if (allNewPostIds.Any())
        {
            // Проверяем, какие посты уже существуют глобально в базе данных
            var globallyExistingPostIds = await dbContext.InstagramPosts
                .AsNoTracking()
                .Where(p => allNewPostIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync();
            
            var newPosts = allPosts
                .Where(p => !existingPostIds.Contains(p.Id) && !globallyExistingPostIds.Contains(p.Id))
                .Select(p => _mapper.Map<InstagramPostEntity>(p));

            foreach (var post in newPosts)
            {
                existingUser.Posts.Add(post);
            }
            
            if (globallyExistingPostIds.Any())
            {
                _logger.LogInformation("Исключено {ExistingPostsCount} уже существующих постов из {TotalPostsCount} для пользователя {Username}.", 
                    globallyExistingPostIds.Count, allNewPostIds.Count, user.Username);
            }
        }

        // 2. Связанные профили
        var existingRelatedUsernames = existingUser.RelatedProfiles.Select(rp => rp.Username).ToHashSet();
        var newRelatedProfiles = (user.RelatedProfiles ?? new List<RelatedProfile>())
            .Where(rp => !existingRelatedUsernames.Contains(rp.Username))
            .Select(rp => _mapper.Map<RelatedProfileEntity>(rp));

        foreach (var profile in newRelatedProfiles)
        {
            existingUser.RelatedProfiles.Add(profile);
        }

        // 3. Внешние ссылки
        var existingUrls = existingUser.ExternalUrls.Select(eu => eu.Url).ToHashSet();
        var newExternalUrls = (user.ExternalUrls ?? new List<ExternalUrl>())
            .Where(eu => !existingUrls.Contains(eu.Url))
            .Select(eu => _mapper.Map<ExternalUrlEntity>(eu));
        
        foreach (var url in newExternalUrls)
        {
            existingUser.ExternalUrls.Add(url);
        }

        await dbContext.SaveChangesAsync();
        _logger.LogInformation("Данные пользователя {Username} успешно обновлены.", user.Username);
    }
} 