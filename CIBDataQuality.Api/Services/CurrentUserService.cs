using CIBDataQuality.Application.Common;
using CIBDataQuality.Application.Interfaces;

namespace CIBDataQuality.Api.Services
{
    /// <summary>Reads the Windows login (DOMAIN\user) that IIS authenticated.</summary>
    public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
    {
        public string UserName
        {
            get
            {
                var identity = httpContextAccessor.HttpContext?.User.Identity;
                return identity is { IsAuthenticated: true, Name: not null } ? identity.Name : SystemUsers.System;
            }
        }
    }
}
