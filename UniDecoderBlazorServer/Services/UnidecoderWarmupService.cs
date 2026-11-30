namespace UniDecoderBlazorServer.Services;

/// <summary>
/// Loads the Unicode data and calculates the character count in the background when the app starts,
/// so the first visitor doesn't have to wait for it.
/// </summary>
public class UnidecoderWarmupService(UnidecoderService unidecoderService, ILogger<UnidecoderWarmupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // run on the thread pool, so app startup is not blocked
        var count = await unidecoderService.GetTotalCharacterCountAsync();
        logger.LogInformation("Warm-up done: {Count} characters known", count);
    }
}
