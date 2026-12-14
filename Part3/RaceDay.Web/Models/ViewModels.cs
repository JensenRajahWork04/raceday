namespace RaceDay.Web.Models
{
    public class ListPage<T>
    {
        public List<T> Items { get; set; } = new();
        public string? Error { get; set; }
    }

    public class ResultRow
    {
        public string EventName { get; set; } = string.Empty;
        public DateTime? EventDate { get; set; }
        public string? CategoryName { get; set; }
        public int? FinishTimeSeconds { get; set; }
        public int? FinishPosition { get; set; }
        public int? TotalFinishers { get; set; }
    }

    public class ProfilePage
    {
        public ProfileForm Form { get; set; } = new();
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? PictureUrl { get; set; }
    }

    public class EventPickerModel
    {
        public List<EventItem> Events { get; set; } = new();
        public int? SelectedEventId { get; set; }
        public string Action { get; set; } = string.Empty;
    }

    public class EventFormPage
    {
        public EventForm Form { get; set; } = new();
        public List<EventTypeItem> Types { get; set; } = new();
        public string? CurrentBannerUrl { get; set; }
    }

    public class DashboardRow
    {
        public EventItem Event { get; set; } = new();
        public int Total { get; set; }
        public int Pending { get; set; }
        public int Confirmed { get; set; }
    }

    public class DashboardPage
    {
        public List<DashboardRow> Rows { get; set; } = new();
        public int TotalEvents { get; set; }
        public int UpcomingEvents { get; set; }
        public int TotalEnrolments { get; set; }
        public DateTime? NextEventDate { get; set; }
        public string? Error { get; set; }
    }

    public class CategoriesPage
    {
        public EventPickerModel Picker { get; set; } = new();
        public List<CategoryItem> Categories { get; set; } = new();
        public CategoryForm Form { get; set; } = new();
        public string? Error { get; set; }
    }

    public class EnrolmentsPage
    {
        public EventPickerModel Picker { get; set; } = new();
        public List<EnrolmentItem> Items { get; set; } = new();
        public string? Error { get; set; }
    }

    public class ResultEntryRow
    {
        public EnrolmentItem Enrolment { get; set; } = new();
        public ResultItem? Result { get; set; }
    }

    public class ResultsPage
    {
        public EventPickerModel Picker { get; set; } = new();
        public List<ResultEntryRow> Rows { get; set; } = new();
        public string? Error { get; set; }
    }
}
