using CIBDataQuality.Application.DTOs;
using CIBDataQuality.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CIBDataQuality.Api.Controllers
{
    [ApiController]
    [Route("api")]
    public class MetadataController(IMetadataService metadataService) : ControllerBase
    {
        /// <summary>Configured Teradata connection names.</summary>
        [HttpGet("connections")]
        public ActionResult<IReadOnlyList<string>> GetConnections() =>
            Ok(metadataService.GetConnections());

        [HttpGet("metadata/{connection}/databases")]
        public async Task<ActionResult<IReadOnlyList<string>>> GetDatabases(string connection, CancellationToken cancellationToken) =>
            Ok(await metadataService.GetDatabasesAsync(connection, cancellationToken));

        [HttpGet("metadata/{connection}/databases/{database}/tables")]
        public async Task<ActionResult<IReadOnlyList<TableDto>>> GetTables(
            string connection, string database, CancellationToken cancellationToken) =>
            Ok(await metadataService.GetTablesAsync(connection, database, cancellationToken));

        /// <summary>Columns with declared type, character set, primary/unique index and whether they're excluded.</summary>
        [HttpGet("metadata/{connection}/databases/{database}/tables/{table}/columns")]
        public async Task<ActionResult<IReadOnlyList<ColumnMetadataDto>>> GetColumns(
            string connection, string database, string table, CancellationToken cancellationToken) =>
            Ok(await metadataService.GetColumnsAsync(connection, database, table, cancellationToken));
    }
}
