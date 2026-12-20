using Clutchova.Models;

namespace Clutchova.ViewModels
{
    public class CoachDashboardViewModel
    {
        public CoachProfile? Profile { get; set; }

        public List<CoachApplication> Applications { get; set; }
            = new List<CoachApplication>();
    }
} 