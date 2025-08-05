public class Movie
{
    public bool adult { get; set; }
    public string backdrop_path { get; set; }
    public string belongs_to_collection { get; set; }
    public List<int> genre_ids { get; set; }
    public int id { get; set; }
    public string original_language { get; set; }
    public string original_title { get; set; }
    public string overview { get; set; }
    public double popularity { get; set; }
    public string poster_path { get; set; }
    public string release_date { get; set; }
    public string title { get; set; }
    public bool video { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }

    public int budget { get; set; }
    public List<Genres> genres { get; set; }
    
    
}

public class TmdbMovieResponse
{
    public int page { get; set; }
    public List<Movie> results { get; set; }
    public int total_pages { get; set; }
    public int total_results { get; set; }
}

public class TmdbVideoResponse
{
    public List<VideoResult> results { get; set; }
}

public class VideoResult
{
    public string iso_639_1 { get; set; }
    public string iso_3166_1 { get; set; }
    public string name { get; set; }
    public string key { get; set; }
    public string site { get; set; }
    public int size { get; set; }
    public string type { get; set; }
    public bool official { get; set; }
    public string published_at { get; set; }
    public string id { get; set; }
}

public class Genres
{
    public int id { get; set; }
    public string name { get; set; }
}