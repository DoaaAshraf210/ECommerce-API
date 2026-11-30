using System.Globalization;
using System.Net;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;

namespace ECommerce.Application.Emails;

public static class EmailTemplates
{
    public const string StoreName = "ECommerce Store";  

    public static (string Subject, string Html) ConfirmEmail(string fullName, string link) => (
        $"Confirm your email - {StoreName}",
        Layout("Confirm your email",
            $"<p>Hello {Enc(fullName)},</p>" +
            "<p>Please confirm your email address to start placing orders.</p>" +
            Button(link, "Confirm email") +
            Muted("This link expires in 1 hour. If you didn't create an account, you can ignore this email.")));

    public static (string Subject, string Html) ResetPassword(string fullName, string link) => (
        $"Reset your password - {StoreName}",
        Layout("Reset your password",
            $"<p>Hello {Enc(fullName)},</p>" +
            "<p>We received a request to reset your password.</p>" +
            Button(link, "Choose a new password") +
            Muted("This link expires in 1 hour. If you didn't request this, you can ignore this email.")));

    public static (string Subject, string Html) OrderConfirmation(string fullName, Order order, string orderUrl)
    {
        var a = order.ShippingAddress;
        var body = $"""
            <p>Hello {Enc(fullName)}, thank you for your order <b>{Enc(order.OrderNumber)}</b>.</p>
            {ItemsTable(order)}
            <p>Shipping to: {Enc(a.FullName)}, {Enc(a.Street)}, {Enc(a.City)}</p>
            {Button(orderUrl, "View your order")}
            """;

        return ($"We received your order {order.OrderNumber}", Layout("Order received", body));
    }

    public static (string Subject, string Html) OrderStatusChanged(string fullName, Order order, string orderUrl)
    {
        var message = order.Status switch
        {
            OrderStatus.Paid => "We have received your payment.",
            OrderStatus.Shipped => "Your order is on its way.",
            OrderStatus.Delivered => "Your order has been delivered. Enjoy!",
            OrderStatus.Cancelled => "Your order was cancelled and the items were returned to stock.",
            _ => "Your order was updated."
        };

        var body = $"""
            <p>Hello {Enc(fullName)},</p>
            <p>{Enc(message)}</p>
            <p>Order <b>{Enc(order.OrderNumber)}</b> - status: <b>{order.Status}</b></p>
            {Button(orderUrl, "View your order")}
            """;

        return ($"Order {order.OrderNumber}: {order.Status}", Layout("Order update", body));
    }

    // ---------- helpers ----------

    private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? "");

    private static string Money(decimal value)
        => "EGP " + value.ToString("N2", CultureInfo.InvariantCulture);

    private static string Button(string link, string text) =>
        $"<p><a href=\"{Enc(link)}\" style=\"display:inline-block;background:#4f46e5;color:#ffffff;" +
        $"padding:12px 20px;border-radius:8px;text-decoration:none\">{Enc(text)}</a></p>";

    private static string Muted(string text)
        => $"<p style=\"color:#64748b;font-size:13px\">{Enc(text)}</p>";

    private static string ItemsTable(Order order)
    {
        var rows = string.Concat(order.Items.Select(i =>
            $"<tr><td style=\"padding:6px 0\">{Enc(i.ProductName)} x {i.Quantity}</td>" +
            $"<td style=\"text-align:right\">{Money(i.LineTotal)}</td></tr>"));

        return "<table style=\"width:100%;border-collapse:collapse\">" + rows +
               "<tr><td style=\"padding-top:8px;border-top:1px solid #e2e8f0\"><b>Total</b></td>" +
               $"<td style=\"padding-top:8px;border-top:1px solid #e2e8f0;text-align:right\"><b>{Money(order.TotalAmount)}</b></td></tr></table>";
    }

    private static string Layout(string title, string bodyHtml) => $"""
        <div style="font-family:Arial,Helvetica,sans-serif;background:#f8fafc;padding:24px">
          <div style="max-width:560px;margin:auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:12px;padding:24px">
            <h2 style="margin:0 0 16px;color:#0f172a">{Enc(title)}</h2>
            {bodyHtml}
            <p style="margin:24px 0 0;color:#64748b;font-size:12px">{Enc(StoreName)}</p>
          </div>
        </div>
        """;
}