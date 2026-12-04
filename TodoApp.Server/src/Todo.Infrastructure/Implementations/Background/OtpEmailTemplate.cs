using System.Net;
using System.Text;

namespace Todo.Infrastructure.Implementations.Background
{
    /// <summary>
    /// HTML for OTP emails: the code is shown large, one digit per box.
    /// Email clients do not run scripts, so a one-click "copy" button is not possible here;
    /// the digits are plain selectable text instead.
    /// </summary>
    public static class OtpEmailTemplate
    {
        public static string Build(string title, string code, int validMinutes)
        {
            var digits = new StringBuilder();
            foreach (var ch in code)
            {
                digits.Append(
                    "<td style=\"padding:0 4px;\"><div style=\"width:44px;height:56px;line-height:56px;" +
                    "text-align:center;font-size:28px;font-weight:600;color:#1f1f1f;background:#ffffff;" +
                    "border-radius:8px;border:1px solid #dadce0;\">")
                    .Append(WebUtility.HtmlEncode(ch.ToString()))
                    .Append("</div></td>");
            }

            return $@"<!doctype html>
<html>
<body style=""margin:0;padding:24px 12px;background:#f6f8fc;font-family:Arial,Helvetica,sans-serif;"">
  <table role=""presentation"" align=""center"" width=""100%"" style=""max-width:480px;background:#eef2f9;border-radius:16px;"" cellpadding=""0"" cellspacing=""0"">
    <tr>
      <td style=""padding:28px 28px 8px 28px;color:#444746;font-size:15px;"">{WebUtility.HtmlEncode(title)}</td>
    </tr>
    <tr>
      <td style=""padding:8px 24px 8px 24px;"">
        <table role=""presentation"" cellpadding=""0"" cellspacing=""0""><tr>{digits}</tr></table>
      </td>
    </tr>
    <tr>
      <td style=""padding:12px 28px 0 28px;color:#5f6368;font-size:13px;"">
        Nhấp đúp vào mã để sao chép: <strong style=""color:#1f1f1f;font-size:15px;user-select:all;"">{WebUtility.HtmlEncode(code)}</strong>
      </td>
    </tr>
    <tr>
      <td style=""padding:16px 28px 28px 28px;color:#5f6368;font-size:13px;line-height:1.5;"">
        Mã có hiệu lực trong {validMinutes} phút. Nếu bạn không yêu cầu mã này, hãy bỏ qua email này và không chia sẻ mã cho bất kỳ ai.
      </td>
    </tr>
  </table>
</body>
</html>";
        }
    }
}
