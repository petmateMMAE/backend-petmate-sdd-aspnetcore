using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PetMate.Application.Access;
using PetMate.Application.Authentication;
using PetMate.Application.Businesses;
using PetMate.Application.Carnet;
using PetMate.Application.Followups;
using PetMate.Application.Images;
using PetMate.Application.Mediator;
using PetMate.Application.Pagination;
using PetMate.Application.Pets;
using PetMate.Application.Security;
using PetMate.Application.Users;
using PetMate.Application.Validation;
using PetMate.Domain.Sessions;

namespace PetMate.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddRequestHandler<TechnicalProbeQuery, string, TechnicalProbeHandler>();
        services.AddAuthentication();
        services.AddUserProfile();
        services.AddPets();
        services.AddCarnet();
        services.AddBusinesses();
        services.TryAddSingleton<MediatorRegistry>();
        services.AddScoped<IMediator, MediatorDispatcher>();
        services.AddScoped<ISender, MediatorDispatcher>();
        return services;
    }

    /// <summary>Casos de uso de autenticación (T018–T021): Register, Login, Refresh y Logout con sus validadores.</summary>
    private static IServiceCollection AddAuthentication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(SessionPolicy.Default);
        services.AddSingleton<AuthTokenIssuer>();
        // Hashing Argon2id acotado: tantos a la vez como núcleos y el doble en cola; lo demás se rechaza con 429 (pm-034).
        services.TryAddSingleton<IPasswordHashingLimiter>(new BoundedPasswordHashingLimiter(Environment.ProcessorCount, Environment.ProcessorCount * 2));

        services.AddRequestHandler<RegisterCommand, AuthResult<AuthTokensResult>, RegisterHandler>();
        services.AddRequestHandler<LoginCommand, AuthResult<AuthTokensResult>, LoginHandler>();
        services.AddRequestHandler<RefreshCommand, AuthResult<AuthTokensResult>, RefreshHandler>();
        services.AddRequestHandler<LogoutCommand, AuthResult<Unit>, LogoutHandler>();
        services.AddRequestValidator<RegisterCommand, RegisterCommandValidator>();
        services.AddRequestValidator<LoginCommand, LoginCommandValidator>();
        services.AddRequestValidator<RefreshCommand, RefreshCommandValidator>();
        services.AddRequestValidator<LogoutCommand, LogoutCommandValidator>();
        services.AddRequestHandler<ForgotPasswordCommand, AuthResult<Unit>, ForgotPasswordHandler>();
        services.AddRequestHandler<ResendVerificationCommand, AuthResult<Unit>, ResendVerificationHandler>();
        services.AddRequestHandler<VerifyEmailCommand, AuthResult<Unit>, VerifyEmailHandler>();
        services.AddRequestValidator<VerifyEmailCommand, VerifyEmailCommandValidator>();
        services.AddRequestHandler<ResetPasswordCommand, AuthResult<Unit>, ResetPasswordHandler>();
        services.AddRequestValidator<ForgotPasswordCommand, ForgotPasswordCommandValidator>();
        services.AddRequestValidator<ResetPasswordCommand, ResetPasswordCommandValidator>();
        return services;
    }

    /// <summary>Perfil propio (pm-037, pm-038): consulta y actualización del usuario autenticado.</summary>
    private static IServiceCollection AddUserProfile(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddRequestHandler<GetMyProfileQuery, UserProfileResult?, GetMyProfileHandler>();
        services.AddRequestHandler<UpdateMyProfileCommand, UserProfileResult?, UpdateMyProfileHandler>();
        services.AddRequestValidator<UpdateMyProfileCommand, UpdateMyProfileCommandValidator>();
        return services;
    }

    /// <summary>Mascotas del Owner (pm-040, pm-042, pm-043, pm-044): crear, detalle, actualizar y eliminar.</summary>
    private static IServiceCollection AddBusinesses(this IServiceCollection services)
    {
        services.AddSingleton<PublicBusinessCache>();
        services.AddRequestHandler<CreateConsultationCommand, AccessOutcome<ConsultationResult>, CreateConsultationHandler>();
        services.AddRequestValidator<CreateConsultationCommand, CreateConsultationCommandValidator>();
        services.AddRequestHandler<AddMedicationCommand, AccessOutcome<ConsultationResult>, AddMedicationHandler>();
        services.AddRequestValidator<AddMedicationCommand, AddMedicationCommandValidator>();
        services.AddRequestHandler<ListConsultationsQuery, CarnetResult<PagedResult<ConsultationSummary>>, ListConsultationsHandler>();
        services.AddRequestValidator<ListConsultationsQuery, ListConsultationsQueryValidator>();
        services.AddRequestHandler<GetConsultationQuery, CarnetResult<ConsultationResult>, GetConsultationHandler>();
        services.AddRequestHandler<CreateVaccineByBusinessCommand, AccessOutcome<VaccineResult>, CreateVaccineByBusinessHandler>();
        services.AddRequestValidator<CreateVaccineByBusinessCommand, CreateVaccineByBusinessCommandValidator>();
        services.AddRequestHandler<CreateDewormingByBusinessCommand, AccessOutcome<DewormingResult>, CreateDewormingByBusinessHandler>();
        services.AddRequestValidator<CreateDewormingByBusinessCommand, CreateDewormingByBusinessCommandValidator>();
        services.AddRequestHandler<GetAttendedPetsQuery, AccessOutcome<PagedResult<AttendedPet>>, GetAttendedPetsHandler>();
        services.AddRequestValidator<GetAttendedPetsQuery, GetAttendedPetsQueryValidator>();
        services.AddRequestHandler<GetHistoryQuery, CarnetResult<PagedResult<HistoryItem>>, GetHistoryHandler>();
        services.AddRequestValidator<GetHistoryQuery, GetHistoryQueryValidator>();
        services.AddRequestHandler<CreateFollowupCommand, AccessOutcome<FollowupResult>, CreateFollowupHandler>();
        services.AddRequestValidator<CreateFollowupCommand, CreateFollowupCommandValidator>();
        services.AddRequestHandler<UpdateFollowupCommand, AccessOutcome<FollowupResult>, UpdateFollowupHandler>();
        services.AddRequestValidator<UpdateFollowupCommand, UpdateFollowupCommandValidator>();
        services.AddRequestHandler<AddFollowupNoteCommand, AccessOutcome<FollowupResult>, AddFollowupNoteHandler>();
        services.AddRequestValidator<AddFollowupNoteCommand, AddFollowupNoteCommandValidator>();
        services.AddRequestHandler<GetFollowupByConsultationQuery, AccessOutcome<FollowupResult>, GetFollowupByConsultationHandler>();
        services.AddRequestHandler<ListFollowupsQuery, AccessOutcome<PagedResult<FollowupResult>>, ListFollowupsHandler>();
        services.AddRequestValidator<ListFollowupsQuery, ListFollowupsQueryValidator>();
        services.AddRequestHandler<SendMessageCommand, AccessOutcome<MessageResult>, SendMessageHandler>();
        services.AddRequestValidator<SendMessageCommand, SendMessageCommandValidator>();
        services.AddRequestHandler<SendPhotoMessageCommand, AccessOutcome<MessageResult>, SendPhotoMessageHandler>();
        services.AddRequestValidator<SendPhotoMessageCommand, SendPhotoMessageCommandValidator>();
        services.AddRequestHandler<GetMessagePhotoUrlQuery, AccessOutcome<MessagePhotoResult>, GetMessagePhotoUrlHandler>();
        services.AddRequestValidator<GetMessagePhotoUrlQuery, GetMessagePhotoUrlQueryValidator>();
        services.AddRequestHandler<ListMessagesQuery, AccessOutcome<MessageList>, ListMessagesHandler>();
        services.AddRequestValidator<ListMessagesQuery, ListMessagesQueryValidator>();
        services.AddRequestHandler<ListConversationsQuery, PagedResult<ConversationSummary>, ListConversationsHandler>();
        services.AddRequestValidator<ListConversationsQuery, ListConversationsQueryValidator>();
        services.AddRequestHandler<MarkReadCommand, AccessOutcome<ConversationSummary>, MarkReadHandler>();
        services.AddRequestValidator<MarkReadCommand, MarkReadCommandValidator>();
        services.AddRequestHandler<ReopenConversationCommand, AccessOutcome<FollowupResult>, ReopenConversationHandler>();
        services.AddRequestValidator<ReopenConversationCommand, ReopenConversationCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Devices.RegisterDeviceCommand, PetMate.Application.Devices.RegisterDeviceStatus, PetMate.Application.Devices.RegisterDeviceHandler>();
        services.AddRequestValidator<PetMate.Application.Devices.RegisterDeviceCommand, PetMate.Application.Devices.RegisterDeviceCommandValidator>();
        services.AddSingleton<PetMate.Application.Accounts.AccountEraser>();
        services.AddRequestHandler<PetMate.Application.Accounts.DeleteAccountCommand, AuthResult<Unit>, PetMate.Application.Accounts.DeleteAccountHandler>();
        services.AddRequestValidator<PetMate.Application.Accounts.DeleteAccountCommand, PetMate.Application.Accounts.DeleteAccountCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Accounts.RequestAccountDeletionCommand, AuthResult<Unit>, PetMate.Application.Accounts.RequestAccountDeletionHandler>();
        services.AddRequestValidator<PetMate.Application.Accounts.RequestAccountDeletionCommand, PetMate.Application.Accounts.RequestAccountDeletionCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Accounts.ConfirmAccountDeletionCommand, AuthResult<Unit>, PetMate.Application.Accounts.ConfirmAccountDeletionHandler>();
        services.AddRequestValidator<PetMate.Application.Accounts.ConfirmAccountDeletionCommand, PetMate.Application.Accounts.ConfirmAccountDeletionCommandValidator>();
        services.AddSingleton<PetMate.Application.Reminders.ReminderScheduler>();
        services.AddSingleton<PetMate.Application.Reminders.ReminderDispatcher>();
        services.AddSingleton<PetMate.Application.Push.PushNotifier>();
        services.AddRequestHandler<PetMate.Application.Reminders.ListRemindersQuery, PagedResult<PetMate.Application.Reminders.ReminderResult>, PetMate.Application.Reminders.ListRemindersHandler>();
        services.AddRequestValidator<PetMate.Application.Reminders.ListRemindersQuery, PetMate.Application.Reminders.ListRemindersQueryValidator>();
        services.AddRequestHandler<PetMate.Application.Reminders.MarkReminderReadCommand, bool, PetMate.Application.Reminders.MarkReminderReadHandler>();
        services.AddRequestValidator<PetMate.Application.Reminders.MarkReminderReadCommand, PetMate.Application.Reminders.MarkReminderReadCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Devices.UnregisterDeviceCommand, bool, PetMate.Application.Devices.UnregisterDeviceHandler>();
        services.AddRequestValidator<PetMate.Application.Devices.UnregisterDeviceCommand, PetMate.Application.Devices.UnregisterDeviceCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Notifications.GetNotificationSettingsQuery, PetMate.Application.Notifications.NotificationSettings, PetMate.Application.Notifications.GetNotificationSettingsHandler>();
        services.AddRequestHandler<PetMate.Application.Notifications.UpdateNotificationSettingsCommand, PetMate.Application.Notifications.NotificationSettings, PetMate.Application.Notifications.UpdateNotificationSettingsHandler>();
        services.AddRequestValidator<PetMate.Application.Notifications.UpdateNotificationSettingsCommand, PetMate.Application.Notifications.UpdateNotificationSettingsCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Assistant.GetAssistantConsentQuery, PetMate.Application.Assistant.AssistantConsent, PetMate.Application.Assistant.GetAssistantConsentHandler>();
        services.AddRequestHandler<PetMate.Application.Assistant.UpdateAssistantConsentCommand, PetMate.Application.Assistant.AssistantConsent, PetMate.Application.Assistant.UpdateAssistantConsentHandler>();
        services.AddRequestValidator<PetMate.Application.Assistant.UpdateAssistantConsentCommand, PetMate.Application.Assistant.UpdateAssistantConsentCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Assistant.GetPetAssistantContextQuery, PetMate.Application.Assistant.PetAssistantContext?, PetMate.Application.Assistant.GetPetAssistantContextHandler>();
        services.AddRequestHandler<PetMate.Application.Assistant.AskAssistantCommand, PetMate.Application.Assistant.AssistantAnswer, PetMate.Application.Assistant.AskAssistantHandler>();
        services.AddRequestValidator<PetMate.Application.Assistant.AskAssistantCommand, PetMate.Application.Assistant.AskAssistantCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Moderation.CheckTextCommand, PetMate.Application.Moderation.ModerationStatus, PetMate.Application.Moderation.CheckTextHandler>();
        services.AddRequestValidator<PetMate.Application.Moderation.CheckTextCommand, PetMate.Application.Moderation.CheckTextCommandValidator>();
        services.AddRequestHandler<PetMate.Application.Moderation.CheckImageCommand, PetMate.Application.Moderation.ModerationStatus, PetMate.Application.Moderation.CheckImageHandler>();
        services.AddRequestHandler<GetNearbyBusinessesQuery, PagedResult<NearbyBusinessItem>, GetNearbyBusinessesHandler>();
        services.AddRequestValidator<GetNearbyBusinessesQuery, GetNearbyBusinessesQueryValidator>();
        services.AddRequestHandler<GetPublicBusinessQuery, PublicBusinessProfile?, GetPublicBusinessHandler>();
        services.AddRequestHandler<CreateAccessGrantCommand, AccessOutcome<AccessGrantResult>, CreateAccessGrantHandler>();
        services.AddRequestValidator<CreateAccessGrantCommand, CreateAccessGrantCommandValidator>();
        services.AddRequestHandler<ResolveScanCommand, AccessOutcome<ScanFicha>, ResolveScanHandler>();
        services.AddRequestValidator<ResolveScanCommand, ResolveScanCommandValidator>();
        services.AddRequestHandler<CreateBusinessCommand, BusinessOutcome<BusinessResult>, CreateBusinessHandler>();
        services.AddRequestHandler<UpdateBusinessLocationCommand, BusinessOutcome<BusinessResult>, UpdateBusinessLocationHandler>();
        services.AddRequestHandler<UpdateBusinessCommand, BusinessOutcome<BusinessResult>, UpdateBusinessHandler>();
        services.AddRequestHandler<DeleteBusinessCommand, BusinessStatus, DeleteBusinessHandler>();
        services.AddRequestHandler<GetOwnBusinessQuery, BusinessOutcome<BusinessResult>, GetOwnBusinessHandler>();
        services.AddRequestValidator<CreateBusinessCommand, CreateBusinessCommandValidator>();
        services.AddRequestValidator<UpdateBusinessLocationCommand, UpdateBusinessLocationCommandValidator>();
        services.AddRequestValidator<UpdateBusinessCommand, UpdateBusinessCommandValidator>();

        services.AddRequestHandler<CreateServiceCommand, BusinessOutcome<ServiceResult>, CreateServiceHandler>();
        services.AddRequestHandler<ListServicesQuery, BusinessOutcome<PagedResult<ServiceResult>>, ListServicesHandler>();
        services.AddRequestHandler<UpdateServiceCommand, BusinessOutcome<ServiceResult>, UpdateServiceHandler>();
        services.AddRequestHandler<DeleteServiceCommand, BusinessStatus, DeleteServiceHandler>();
        services.AddRequestValidator<CreateServiceCommand, CreateServiceCommandValidator>();
        services.AddRequestValidator<ListServicesQuery, ListServicesQueryValidator>();
        services.AddRequestValidator<UpdateServiceCommand, UpdateServiceCommandValidator>();
        return services;
    }

    private static IServiceCollection AddCarnet(this IServiceCollection services)
    {
        services.AddRequestHandler<CreateVaccineCommand, CarnetResult<VaccineResult>, CreateVaccineHandler>();
        services.AddRequestHandler<ListVaccinesQuery, CarnetResult<PagedResult<VaccineResult>>, ListVaccinesHandler>();
        services.AddRequestHandler<DeleteVaccineCommand, CarnetStatus, DeleteVaccineHandler>();
        services.AddRequestValidator<CreateVaccineCommand, CreateVaccineCommandValidator>();
        services.AddRequestValidator<ListVaccinesQuery, ListVaccinesQueryValidator>();

        services.AddRequestHandler<CreateDewormingCommand, CarnetResult<DewormingResult>, CreateDewormingHandler>();
        services.AddRequestHandler<ListDewormingsQuery, CarnetResult<PagedResult<DewormingResult>>, ListDewormingsHandler>();
        services.AddRequestHandler<DeleteDewormingCommand, CarnetStatus, DeleteDewormingHandler>();
        services.AddRequestValidator<CreateDewormingCommand, CreateDewormingCommandValidator>();
        services.AddRequestValidator<ListDewormingsQuery, ListDewormingsQueryValidator>();

        services.AddRequestHandler<CreateWeightCommand, CarnetResult<WeightResult>, CreateWeightHandler>();
        services.AddRequestHandler<ListWeightsQuery, CarnetResult<PagedResult<WeightResult>>, ListWeightsHandler>();
        services.AddRequestValidator<CreateWeightCommand, CreateWeightCommandValidator>();
        services.AddRequestValidator<ListWeightsQuery, ListWeightsQueryValidator>();

        services.AddRequestHandler<CreateAllergyCommand, CarnetResult<AllergyResult>, CreateAllergyHandler>();
        services.AddRequestHandler<ListAllergiesQuery, CarnetResult<PagedResult<AllergyResult>>, ListAllergiesHandler>();
        services.AddRequestHandler<UpdateAllergyCommand, CarnetResult<AllergyResult>, UpdateAllergyHandler>();
        services.AddRequestHandler<DeleteAllergyCommand, CarnetStatus, DeleteAllergyHandler>();
        services.AddRequestValidator<CreateAllergyCommand, CreateAllergyCommandValidator>();
        services.AddRequestValidator<UpdateAllergyCommand, UpdateAllergyCommandValidator>();
        services.AddRequestValidator<ListAllergiesQuery, ListAllergiesQueryValidator>();
        return services;
    }

    private static IServiceCollection AddPets(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddRequestHandler<CreatePetCommand, CreatePetOutcome, CreatePetHandler>();
        services.AddRequestHandler<GetMyPetQuery, PetResult?, GetMyPetHandler>();
        services.AddRequestHandler<ListMyPetsQuery, PagedResult<PetResult>, ListMyPetsHandler>();
        services.AddRequestValidator<ListMyPetsQuery, ListMyPetsQueryValidator>();
        services.AddRequestHandler<UpdateMyPetCommand, PetResult?, UpdateMyPetHandler>();
        services.AddRequestHandler<DeleteMyPetCommand, bool, DeleteMyPetHandler>();
        services.AddRequestHandler<GetPetQrQuery, PetQrResult?, GetPetQrHandler>();
        services.AddRequestHandler<RegeneratePetQrCommand, PetQrResult?, RegeneratePetQrHandler>();
        services.AddRequestValidator<CreatePetCommand, CreatePetCommandValidator>();
        services.AddRequestValidator<UpdateMyPetCommand, UpdateMyPetCommandValidator>();

        // Fotos (pm-080, pm-081, pm-111). El contenido ya llega validado desde el controlador.
        services.AddRequestHandler<UploadPetPhotoCommand, PetPhotoResult?, UploadPetPhotoHandler>();
        services.AddRequestHandler<DeletePetPhotoCommand, bool, DeletePetPhotoHandler>();
        services.AddRequestHandler<GetPetPhotoUrlQuery, PetPhotoResult?, GetPetPhotoUrlHandler>();
        services.AddRequestHandler<UploadBusinessPhotoCommand, BusinessOutcome<Uri>, UploadBusinessPhotoHandler>();
        services.AddRequestHandler<DeleteBusinessPhotoCommand, BusinessStatus, DeleteBusinessPhotoHandler>();
        return services;
    }

    /// <summary>
    /// Registra de forma explícita un handler y su invocador, que incorpora los validadores
    /// <see cref="IRequestValidator{TRequest}"/> registrados para el mismo request.
    /// </summary>
    public static IServiceCollection AddRequestHandler<TRequest, TResponse, THandler>(this IServiceCollection services)
        where TRequest : IRequest<TResponse>
        where THandler : class, IRequestHandler<TRequest, TResponse>
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IRequestHandler<TRequest, TResponse>, THandler>();
        services.AddSingleton<IRequestInvoker>(provider => new RequestInvoker<TRequest, TResponse>(
            provider.GetRequiredService<IRequestHandler<TRequest, TResponse>>(),
            provider.GetServices<IRequestValidator<TRequest>>()));
        return services;
    }

    /// <summary>Registra un validador de request; pueden existir varios por request.</summary>
    public static IServiceCollection AddRequestValidator<TRequest, TValidator>(this IServiceCollection services)
        where TValidator : class, IRequestValidator<TRequest>
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IRequestValidator<TRequest>, TValidator>();
        return services;
    }
}
