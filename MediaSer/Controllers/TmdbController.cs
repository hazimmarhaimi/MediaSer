using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using MediaSer.Models;

[Route("api/[controller]")]
[ApiController]
public class TmdbController : ControllerBase
{
    private readonly HttpClient _httpClient;
    private readonly TmdbApiSettings _tmdbApiSettings;
    private readonly ILogger<TmdbController> _logger;

    public TmdbController(IHttpClientFactory httpClientFactory, IOptions<TmdbApiSettings> tmdbApiSettings, ILogger<TmdbController> logger)
    {
        _httpClient = httpClientFactory.CreateClient();
        _tmdbApiSettings = tmdbApiSettings.Value;
        _logger = logger;
    }

    [HttpGet("movies")]
    public async Task<IActionResult> GetPopularMovies()
    {
        _logger.LogInformation("Fetching popular movies from TMDB");

        try
        {
            var requestUrl = $"{_tmdbApiSettings.BaseUrl}/movie/popular?api_key={_tmdbApiSettings.ApiKey}&language=en-US&page=1";
            var response = await _httpClient.GetAsync(requestUrl);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to fetch movies from TMDB. Status: {StatusCode}", response.StatusCode);
                return StatusCode((int)response.StatusCode, "Error fetching movies from TMDB.");
            }

            var content = await response.Content.ReadAsStringAsync();
            var movieResponse = JsonSerializer.Deserialize<TmdbMovieResponse>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (movieResponse?.results == null || !movieResponse.results.Any())
            {
                _logger.LogWarning("No movies found in TMDB response");
                return NotFound("No movies found.");
            }

            return Ok(movieResponse.results);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP request error while fetching movies from TMDB");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while fetching movies.");
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON deserialization error while fetching movies from TMDB");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing the movie data.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while fetching movies from TMDB");
            return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected error occurred.");
        }
    }
    
    
    [HttpGet("trailer/{movieId}")]
public async Task<IActionResult> GetTrailer(int movieId)
{
    _logger.LogInformation("Fetching trailer and details for TMDB ID: {MovieId}", movieId);

    try
    {
        // First request: Fetch video data
        var requestUrl = $"{_tmdbApiSettings.BaseUrl}/movie/{movieId}/videos?api_key={_tmdbApiSettings.ApiKey}&language=en-US";
        var response = await _httpClient.GetAsync(requestUrl);

        // Second request: Fetch movie details
        var requestMovieDetailsUrl = $"{_tmdbApiSettings.BaseUrl}/movie/{movieId}?api_key={_tmdbApiSettings.ApiKey}&language=en-US";
        var responseMovieDetails = await _httpClient.GetAsync(requestMovieDetailsUrl);

        // Check if both requests were successful
        if (!response.IsSuccessStatusCode || !responseMovieDetails.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            var errorDetailsContent = await responseMovieDetails.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to fetch trailer or details. Status (Videos): {VideoStatus}, Status (Details): {DetailsStatus}, Error: {ErrorContent}", 
                response.StatusCode, responseMovieDetails.StatusCode, errorContent ?? errorDetailsContent);
            return StatusCode((int)response.StatusCode, $"Error fetching trailer or details: {errorContent ?? errorDetailsContent}");
        }

        // Deserialize video response
        var content = await response.Content.ReadAsStringAsync();
        var videoResponse = JsonSerializer.Deserialize<TmdbVideoResponse>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        // Deserialize movie details response
        var detailsContent = await responseMovieDetails.Content.ReadAsStringAsync();
        var movieDetails = JsonSerializer.Deserialize<Movie>(detailsContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        // Find the trailer
        var trailer = videoResponse?.results?.FirstOrDefault(r => r.type == "Trailer" && r.site == "YouTube");
        if (trailer == null)
        {
            _logger.LogWarning("No trailer found for TMDB ID: {MovieId}", movieId);
            return NotFound($"No trailer available for movie ID: {movieId}");
        }

        var trailerUrl = $"https://www.youtube.com/embed/{trailer.key}";

        // Return combined response with trailer URL and movie title
        return Ok(new 
        { 
            TrailerUrl = trailerUrl,
            MovieTitle = movieDetails?.title ?? "Unknown Movie"
        });
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Unexpected error while fetching trailer or details for movie ID: {MovieId}", movieId);
        return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected error occurred.");
    }
}

}