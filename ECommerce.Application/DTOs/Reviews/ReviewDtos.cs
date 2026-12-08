namespace ECommerce.Application.DTOs.Reviews;

public enum ReviewSort { Newest = 0, Highest = 1, Lowest = 2 }

public record SaveReviewDto(int Rating, string? Comment);

public record ReviewDto(
    int Id, int ProductId, int Rating, string? Comment,
    string ReviewerName, DateTime CreatedAt, DateTime? UpdatedAt);

public record MyReviewDto(
    int Id, int ProductId, string ProductName, string? ProductImageUrl,
    int Rating, string? Comment, bool IsHidden, DateTime CreatedAt, DateTime? UpdatedAt);

public record AdminReviewDto(
    int Id, int ProductId, string ProductName, Guid UserId, string ReviewerName,
    int Rating, string? Comment, bool IsHidden, DateTime CreatedAt, DateTime? UpdatedAt);

public record RatingBucketDto(int Stars, int Count);
public record RatingSummaryDto(double Average, int Count, List<RatingBucketDto> Distribution);
public record ReviewEligibilityDto(bool CanReview, string? Reason, int? ExistingReviewId);

public class ReviewQueryParams
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public ReviewSort Sort { get; set; } = ReviewSort.Newest;
}

public class AdminReviewQueryParams
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int? ProductId { get; set; }
    public bool? IsHidden { get; set; }
    public int? Rating { get; set; }
    public string? Search { get; set; }
}