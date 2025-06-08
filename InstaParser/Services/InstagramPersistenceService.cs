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
        _logger.LogInformation("Новый пользователь {Username}. Сохранение данных...", user.Username);
        var userEntity = _mapper.Map<InstagramUserEntity>(user);
        
        userEntity.BusinessCategoryName ??= string.Empty;
        
        // Маппим дочерние коллекции для нового пользователя
        userEntity.Posts = user.LatestPosts.Concat(user.LatestIgtvVideos)
            .Select(p => _mapper.Map<InstagramPostEntity>(p)).ToList();
        userEntity.RelatedProfiles = user.RelatedProfiles
            .Select(rp => _mapper.Map<RelatedProfileEntity>(rp)).ToList();
        userEntity.ExternalUrls = user.ExternalUrls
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

        // 1. Посты
        var existingPostIds = existingUser.Posts.Select(p => p.Id).ToHashSet();
        var newPosts = user.LatestPosts.Concat(user.LatestIgtvVideos)
            .Where(p => !existingPostIds.Contains(p.Id))
            .Select(p => _mapper.Map<InstagramPostEntity>(p));

        foreach (var post in newPosts)
        {
            existingUser.Posts.Add(post);
        }

        // 2. Связанные профили
        var existingRelatedUsernames = existingUser.RelatedProfiles.Select(rp => rp.Username).ToHashSet();
        var newRelatedProfiles = user.RelatedProfiles
            .Where(rp => !existingRelatedUsernames.Contains(rp.Username))
            .Select(rp => _mapper.Map<RelatedProfileEntity>(rp));

        foreach (var profile in newRelatedProfiles)
        {
            existingUser.RelatedProfiles.Add(profile);
        }

        // 3. Внешние ссылки
        var existingUrls = existingUser.ExternalUrls.Select(eu => eu.Url).ToHashSet();
        var newExternalUrls = user.ExternalUrls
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