using System.Security.Claims;

namespace MacroFlowAtlas.Services;

/// <summary>Phân biệt nhân viên nội bộ và tài khoản bên ngoài theo vai trò trong phiên SSO.</summary>
public static class AccessRules
{
    // Liệt kê vai nội bộ được phép (danh mục vai của MiniSSO và hai vai phân tích của app): vai lạ hoặc "service" là bên ngoài.
    private static readonly string[] Internal = ["admin", "superadmin", "systemtenantadmin", "networkadmin", "companyadmin", "manager", "director", "hr", "sales", "accountant", "warehouse", "kho", "dropshipmanager", "macroanalyst", "portfoliomanager", "user"];
    private static readonly string[] StaffOnly = ["/api/v1/bi/pulses", "/api/v1/bi/digests", "/api/v1/bi/alert-rules", "/api/v1/bi/alert-history", "/api/v1/scanner/logs"];
    private static readonly string[] Shared = ["/api/v1/flows", "/api/v1/products", "/api/v1/forecast", "/api/v1/knowledge/reload-packs", "/api/v1/scanner", "/api/v1/realtime", "/api/v1/watchlist", "/api/v1/bi/snapshots"];

    /// <summary>Tài khoản tự đăng ký ở MiniSSO chưa được quản trị gán tổ chức.</summary>
    private static bool IsUnassigned(ClaimsPrincipal user) => user.Claims.Any(c => c.Type == "tenant" && c.Value.Equals("CHUA-GAN", StringComparison.OrdinalIgnoreCase));

    public static bool IsExternal(ClaimsPrincipal user)
    {
        var roles = user.Claims.Where(c => c.Type is "role" or "roles" or ClaimTypes.Role)
            .SelectMany(c => c.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
        return IsUnassigned(user) || (roles.Count > 0 && !roles.Any(r => Internal.Contains(r.ToLowerInvariant())));
    }

    /// <summary>
    /// Số liệu vĩ mô, sản phẩm, quy tắc cảnh báo dùng chung cho mọi người xem: tài khoản đại lý, khách hàng chỉ đọc.
    /// Danh sách người nhận bản tin là dữ liệu nội bộ: chưa đăng nhập hoặc tài khoản ngoài đều không xem được.
    /// </summary>
    public static int? Block(ClaimsPrincipal user, string method, PathString path)
    {
        var staffOnly = StaffOnly.Any(p => path.StartsWithSegments(p));
        if (staffOnly && user.Identity?.IsAuthenticated != true) return StatusCodes.Status401Unauthorized;
        if (!IsExternal(user)) return null;
        var write = !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method);
        return staffOnly || (write && Shared.Any(p => path.StartsWithSegments(p))) ? StatusCodes.Status403Forbidden : null;
    }
}
