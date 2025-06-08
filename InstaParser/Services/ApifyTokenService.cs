using InstaParser.Data;
using InstaParser.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace InstaParser.Services
{
    public class ApifyTokenService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ApifyTokenService> _logger;

        public ApifyTokenService(ApplicationDbContext context, ILogger<ApifyTokenService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<string> GetNextAvailableTokenAsync()
        {
            _logger.LogInformation("Поиск доступного токена Apify...");

            var thirtyOneDaysAgo = DateTime.UtcNow.AddDays(-31);

            var tokenEntity = await _context.ApifyTokens
                .Where(t => t.LastUsedDate == null || t.LastUsedDate <= thirtyOneDaysAgo)
                .OrderBy(t => t.LastUsedDate)
                .FirstOrDefaultAsync();

            if (tokenEntity == null)
            {
                _logger.LogError("Свободный токен Apify не найден.");
                throw new Exception("No available Apify token found.");
            }

            _logger.LogInformation("Найден токен Apify с ID: {TokenId}", tokenEntity.Id);
            return tokenEntity.Token;
        }

        public async Task UpdateTokenUsageAsync(string token)
        {
            var tokenEntity = await _context.ApifyTokens.FirstOrDefaultAsync(t => t.Token == token);
            if (tokenEntity != null)
            {
                tokenEntity.LastUsedDate = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                _logger.LogInformation("Дата использования токена Apify с ID {TokenId} обновлена.", tokenEntity.Id);
            }
            else
            {
                _logger.LogWarning("Попытка обновить дату использования для несуществующего токена Apify.");
            }
        }
    }
} 