namespace Projeto1_IF.Models
{
    public class RoleAssignmentViewModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public IList<string> AssignedRoles { get; set; }
        public List<string> AvailableRoles { get; set; }
    }
}
