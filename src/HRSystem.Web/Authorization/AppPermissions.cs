namespace HRSystem.Web.Authorization
{
    public static class AppPermissions
    {
        public static class AdminPanel
        {
            public const string Access =
                "AdminPanel.Access";

            public const string ManageUsers =
                "AdminPanel.ManageUsers";

            public const string ManageRoles =
                "AdminPanel.ManageRoles";

            public const string ManagePermissions =
                "AdminPanel.ManagePermissions";
        }

        public static class Employees
        {
            public const string View =
                "Employees.View";

            public const string Create =
                "Employees.Create";

            public const string Edit =
                "Employees.Edit";

            public const string Delete =
                "Employees.Delete";
        }

        public static class Attendance
        {
            public const string ViewOwn =
                "Attendance.ViewOwn";

            public const string ViewAll =
                "Attendance.ViewAll";

            public const string Manage =
                "Attendance.Manage";
        }

        public static class Leaves
        {
            public const string View =
                "Leaves.View";

            public const string Create =
                "Leaves.Create";

            public const string Edit =
                "Leaves.Edit";

            public const string Delete =
                "Leaves.Delete";

            public const string Approve =
                "Leaves.Approve";
        }

        public static class Missions
        {
            public const string View =
                "Missions.View";

            public const string Create =
                "Missions.Create";

            public const string Edit =
                "Missions.Edit";

            public const string Delete =
                "Missions.Delete";

            public const string Approve =
                "Missions.Approve";
        }

        public static class Permissions
        {
            public const string View =
                "Permissions.View";

            public const string Create =
                "Permissions.Create";

            public const string Edit =
                "Permissions.Edit";

            public const string Delete =
                "Permissions.Delete";

            public const string Approve =
                "Permissions.Approve";
        }

        public static class Reports
        {
            public const string ViewOwn =
                "Reports.ViewOwn";

            public const string ViewTeam =
                "Reports.ViewTeam";

            public const string ViewAll =
                "Reports.ViewAll";
        }

        public static IReadOnlyList<string> GetAll()
        {
            return new List<string>
            {
                AdminPanel.Access,
                AdminPanel.ManageUsers,
                AdminPanel.ManageRoles,
                AdminPanel.ManagePermissions,

                Employees.View,
                Employees.Create,
                Employees.Edit,
                Employees.Delete,

                Attendance.ViewOwn,
                Attendance.ViewAll,
                Attendance.Manage,

                Leaves.View,
                Leaves.Create,
                Leaves.Edit,
                Leaves.Delete,
                Leaves.Approve,

                Missions.View,
                Missions.Create,
                Missions.Edit,
                Missions.Delete,
                Missions.Approve,

                Permissions.View,
                Permissions.Create,
                Permissions.Edit,
                Permissions.Delete,
                Permissions.Approve,

                Reports.ViewOwn,
                Reports.ViewTeam,
                Reports.ViewAll
            };
        }
    }
}