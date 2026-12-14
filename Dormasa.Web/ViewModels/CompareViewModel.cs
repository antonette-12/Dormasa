using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class CompareItemViewModel
    {
        public Accommodation Listing { get; set; } = null!;
        public string LandlordShortName { get; set; } = string.Empty;
        public bool IsVerifiedLandlord { get; set; } = true;
        public bool IsLowestPrice { get; set; }
        public bool IsHighestRated { get; set; }
        public bool IsClosest { get; set; }
    }

    public class CompareAmenityRowViewModel
    {
        public string Name { get; set; } = string.Empty;
        public List<bool> IncludedPerItem { get; set; } = new();
        public bool IsIncludedInAll { get; set; }
        public bool HasDifference { get; set; }
    }

    public class CompareViewModel
    {
        public const int MaxCompareItems = 3;

        public List<CompareItemViewModel> Items { get; set; } = new();
        public List<CompareAmenityRowViewModel> AmenityRows { get; set; } = new();
        public List<string> CommonAmenities { get; set; } = new();
        public string HiddenAmenitiesSummary { get; set; } = string.Empty;

        public bool ShowOnlyDifferences { get; set; } = true;
        public bool UsedDefaultSelection { get; set; }

        public bool HasPriceDifference { get; set; }
        public bool HasRatingDifference { get; set; }
        public bool HasDistanceDifference { get; set; }
        public bool HasTypeDifference { get; set; }
        public bool HasDormTypeDifference { get; set; }
        public bool HasRoomDifference { get; set; }
        public bool HasSlotsDifference { get; set; }
        public bool HasDepositDifference { get; set; }
        public bool HasAdvanceDifference { get; set; }
    }
}