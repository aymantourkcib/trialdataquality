using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Common
{
    /// <summary>Mapped to HTTP 404 by the API.</summary>
    public class NotFoundException(string message) : Exception(message);

    /// <summary>Mapped to HTTP 400 by the API.</summary>
    public class BadRequestException(string message) : Exception(message);
}
