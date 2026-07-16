using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace ServiceTemplate.Common;

/// <summary>
/// This service trusts requests as pre-authenticated — auth (JWT issuance/validation)
/// lives in a dedicated auth service. If a caller identity is needed here, read whatever
/// header or claim the upstream gateway/auth service injects (e.g. an internal
/// "X-User-Id" header) and add an accessor below once that contract is defined.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
public class BaseController : ControllerBase
{
}
