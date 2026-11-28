using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.DTOs
{
    public record TableDto(string TableName, string TableKind);

    public record ColumnMetadataDto(
    int ColumnId,
    string ColumnName,
    string? DeclaredType,
    string? CharacterSet,
    bool? Nullable,
    bool IsPrimaryIndex,
    bool IsUniqueIndex,
    bool IsExcluded);

}
