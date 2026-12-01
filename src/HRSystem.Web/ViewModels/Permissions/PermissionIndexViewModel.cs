using System.Collections.Generic;

namespace HRSystem.Web.ViewModels.Permissions
{
    public class PermissionIndexViewModel
    {
        public List<PermissionListViewModel> Permissions { get; set; }
            = new List<PermissionListViewModel>();

        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; set; }

        public int PageSize { get; set; } = 10;

        public int TotalItems { get; set; }

        public bool HasPreviousPage
        {
            get
            {
                return CurrentPage > 1;
            }
        }

        public bool HasNextPage
        {
            get
            {
                return CurrentPage < TotalPages;
            }
        }
    }
}