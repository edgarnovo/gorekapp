using GoRekapp.Models.Domain;

namespace GoRekapp.Services.Interfaces;

public interface IOAuthService
{
	Task<string> RequestTokenAsync(string authCode, string scope);
	Task<TokenTableEntity> RefreshTokenAsync(TokenTableEntity expiredToken);
	Task<TokenTableEntity> GetValidTokenAsync(long ownerId);
	Task CleanupExpiredTokensAsync(long ownerId);
}
