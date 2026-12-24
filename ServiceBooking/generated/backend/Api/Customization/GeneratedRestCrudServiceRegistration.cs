#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Demo.ServiceBooking.Api.Customization;

public static class GeneratedRestCrudServiceRegistration
{
    public static IServiceCollection AddGeneratedRestCrudServices(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<BookingAccountService>();
        services.AddScoped<BookingAccountDefaultCreateMutator>();
        services.AddScoped<BookingAccountDefaultUpdateMutator>();
        services.AddScoped<BookingAccountDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<BookingAccount, CreateBookingAccountRequest>, BookingAccountDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<BookingAccount, UpdateBookingAccountRequest>, BookingAccountDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<BookingAccount>, BookingAccountDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<BookingAccount, CreateBookingAccountRequest>, BookingAccountStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<BookingAccount, UpdateBookingAccountRequest>, BookingAccountStandardUpdateValidator>();
        services.AddScoped<BusinessService>();
        services.AddScoped<BusinessDefaultCreateMutator>();
        services.AddScoped<BusinessDefaultUpdateMutator>();
        services.AddScoped<BusinessDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<Business, CreateBusinessRequest>, BusinessDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<Business, UpdateBusinessRequest>, BusinessDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<Business>, BusinessDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<Business, CreateBusinessRequest>, BusinessStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<Business, UpdateBusinessRequest>, BusinessStandardUpdateValidator>();
        services.AddScoped<ScheduleRuleService>();
        services.AddScoped<ScheduleRuleDefaultCreateMutator>();
        services.AddScoped<ScheduleRuleDefaultUpdateMutator>();
        services.AddScoped<ScheduleRuleDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<ScheduleRule, CreateScheduleRuleRequest>, ScheduleRuleDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<ScheduleRule, UpdateScheduleRuleRequest>, ScheduleRuleDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<ScheduleRule>, ScheduleRuleDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<ScheduleRule, CreateScheduleRuleRequest>, ScheduleRuleStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<ScheduleRule, UpdateScheduleRuleRequest>, ScheduleRuleStandardUpdateValidator>();
        services.AddScoped<BookingSlotService>();
        services.AddScoped<BookingSlotDefaultCreateMutator>();
        services.AddScoped<BookingSlotDefaultUpdateMutator>();
        services.AddScoped<BookingSlotDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<BookingSlot, CreateBookingSlotRequest>, BookingSlotDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<BookingSlot, UpdateBookingSlotRequest>, BookingSlotDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<BookingSlot>, BookingSlotDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<BookingSlot, CreateBookingSlotRequest>, BookingSlotStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<BookingSlot, UpdateBookingSlotRequest>, BookingSlotStandardUpdateValidator>();
        services.AddScoped<BookingService>();
        services.AddScoped<BookingDefaultCreateMutator>();
        services.AddScoped<BookingDefaultUpdateMutator>();
        services.AddScoped<BookingDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<Booking, CreateBookingRequest>, BookingDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<Booking, UpdateBookingRequest>, BookingDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<Booking>, BookingDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<Booking, CreateBookingRequest>, BookingStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<Booking, UpdateBookingRequest>, BookingStandardUpdateValidator>();
        services.AddScoped<WebhookDeliveryService>();
        services.AddScoped<WebhookDeliveryDefaultCreateMutator>();
        services.AddScoped<WebhookDeliveryDefaultUpdateMutator>();
        services.AddScoped<WebhookDeliveryDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<WebhookDelivery, CreateWebhookDeliveryRequest>, WebhookDeliveryDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<WebhookDelivery, UpdateWebhookDeliveryRequest>, WebhookDeliveryDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<WebhookDelivery>, WebhookDeliveryDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<WebhookDelivery, CreateWebhookDeliveryRequest>, WebhookDeliveryStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<WebhookDelivery, UpdateWebhookDeliveryRequest>, WebhookDeliveryStandardUpdateValidator>();
        services.AddScoped<RoleService>();
        services.AddScoped<RoleDefaultCreateMutator>();
        services.AddScoped<RoleDefaultUpdateMutator>();
        services.AddScoped<RoleDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<Role, CreateRoleRequest>, RoleDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<Role, UpdateRoleRequest>, RoleDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<Role>, RoleDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<Role, CreateRoleRequest>, RoleStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<Role, UpdateRoleRequest>, RoleStandardUpdateValidator>();
        services.AddScoped<PermissionService>();
        services.AddScoped<PermissionDefaultCreateMutator>();
        services.AddScoped<PermissionDefaultUpdateMutator>();
        services.AddScoped<PermissionDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<Permission, CreatePermissionRequest>, PermissionDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<Permission, UpdatePermissionRequest>, PermissionDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<Permission>, PermissionDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<Permission, CreatePermissionRequest>, PermissionStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<Permission, UpdatePermissionRequest>, PermissionStandardUpdateValidator>();
        services.AddScoped<RolePermissionService>();
        services.AddScoped<RolePermissionDefaultCreateMutator>();
        services.AddScoped<RolePermissionDefaultUpdateMutator>();
        services.AddScoped<RolePermissionDefaultDeleteMutator>();
        services.TryAddScoped<IRestCreateMutator<RolePermission, CreateRolePermissionRequest>, RolePermissionDefaultCreateMutator>();
        services.TryAddScoped<IRestUpdateMutator<RolePermission, UpdateRolePermissionRequest>, RolePermissionDefaultUpdateMutator>();
        services.TryAddScoped<IRestDeleteMutator<RolePermission>, RolePermissionDefaultDeleteMutator>();
        services.AddScoped<IRestCreateValidator<RolePermission, CreateRolePermissionRequest>, RolePermissionStandardCreateValidator>();
        services.AddScoped<IRestUpdateValidator<RolePermission, UpdateRolePermissionRequest>, RolePermissionStandardUpdateValidator>();
        services.AddScoped<RestCrudMutationIdempotencyService>();
        return services;
    }
}
