using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface ICurrentUserService
    {
        /// <summary>Windows login (DOMAIN\user) of the caller, or SYSTEM outside an HTTP request.</summary>
        string UserName { get; }
    }
}
