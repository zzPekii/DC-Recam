namespace CampSingle.Models.Enums;

public enum MediaType
{
    Unspecified = 0,
    Picture = 1,
    Image = Picture,
    Video = 2,
    FloorPlan = 3,
    Document = FloorPlan,
    VRTour = 4,
    VirtualReality = VRTour
}
