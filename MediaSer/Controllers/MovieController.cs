using Microsoft.AspNetCore.Mvc;

public class MovieController : Controller
{
    [Route("Tmdb/PlayTrailer")]
    public IActionResult PlayTrailer(string trailerUrl,string trailerTitle)
    {
        if (string.IsNullOrEmpty(trailerUrl))
        {
            
            return NotFound("Trailer URL is missing.");
        }

        // Decode the URL and set ViewData
        var decodedUrl = Uri.UnescapeDataString(trailerUrl);
        ViewData["TrailerUrl"] = decodedUrl;

        // Optionally fetch movie title using movieId (if passed) or hardcode for now
        ViewData["MovieTitle"] = trailerTitle; // Replace with dynamic title if needed

        return View();
    }
    
    // [HttpGet("play/{movieId}")]
    // public async Task<IActionResult> PlayMovie(int movieId)
    // {
    //     //_logger.LogInformation("Request to play movie with TMDB ID: {MovieId}", movieId);
    //
    //     try
    //     {
    //         var movieIdToPlaylistMap = new Dictionary<int, string>
    //         {
    //             { 755898, "samplevid.m3u8" }
    //         };
    //
    //         if (!movieIdToPlaylistMap.TryGetValue(movieId, out string playlistFile))
    //         {
    //             //_logger.LogWarning("No HLS playlist found for TMDB ID: {MovieId}", movieId);
    //             return NotFound($"No movie found for TMDB ID: {movieId}");
    //         }
    //
    //         var filePath = Path.Combine(_mediaHlsPath, playlistFile);
    //         if (!System.IO.File.Exists(filePath))
    //         {
    //             _logger.LogWarning("HLS file not found: {FilePath}", filePath);
    //             return NotFound($"HLS file not found for movie ID: {movieId}");
    //         }
    //
    //         string mimeType = "application/x-mpegURL";
    //         _logger.LogInformation("Serving HLS file for movie ID: {MovieId}", movieId);
    //         return PhysicalFile(filePath, mimeType);
    //     }
    //     catch (UnauthorizedAccessException ex)
    //     {
    //         _logger.LogError(ex, "Access denied to HLS file for movie ID: {MovieId}", movieId);
    //         return StatusCode(StatusCodes.Status403Forbidden, "Access to the requested file is denied.");
    //     }
    //     catch (IOException ex)
    //     {
    //         _logger.LogError(ex, "IO error while accessing HLS file for movie ID: {MovieId}", movieId);
    //         return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while accessing the file.");
    //     }
    //     catch (Exception ex)
    //     {
    //         _logger.LogError(ex, "Unexpected error while playing movie ID: {MovieId}", movieId);
    //         return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected error occurred.");
    //     }
    // }
}