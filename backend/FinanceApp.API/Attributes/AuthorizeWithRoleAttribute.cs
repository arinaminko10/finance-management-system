using Microsoft.AspNetCore.Authorization;

namespace FinanceApp.API.Attributes
{
    public class AuthorizeWithRoleAttribute : AuthorizeAttribute
    {
        public AuthorizeWithRoleAttribute(params string[] roles)
        {
            Roles = string.Join(",", roles);
        }
    }
}
