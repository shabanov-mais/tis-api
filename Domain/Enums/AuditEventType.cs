namespace TaskApi.Domain.Enums;

public enum AuditEventType
{
    Login,
    UserCreated,
    CredentialsChanged,
    UserUpdated,
    UserDeleted,
    TaskCompleted,
    TaskStatusChanged,
    TaskCommented,
    SubtaskChanged,
    TaskCreated,
    TaskUpdated,
    TaskDeleted,
    AnnouncementSent,
    AnnouncementDeleted,
    InstitutionCreated,
    InstitutionUpdated,
    InstitutionDeleted,
    DepartmentCreated,
    DepartmentUpdated,
    DepartmentDeleted,
    ChatMessageSent,
    ChatMessageUpdated,
    ChatMessageDeleted,
    NoteCreated,
    NoteUpdated,
    NoteDeleted
}

public static class AuditEventTypeValues
{
    // DB-də ingilis snake_case dəyərləri saxlanılır.
    // ToApiValue köhnə azərbaycanca dəyərləri də çevirir — köhnə sətirlər/rollback üçün.
    public static string ToStorageValue(this AuditEventType type) => type switch
    {
        AuditEventType.Login => "login",
        AuditEventType.UserCreated => "user_created",
        AuditEventType.CredentialsChanged => "credentials_changed",
        AuditEventType.UserUpdated => "user_updated",
        AuditEventType.UserDeleted => "user_deleted",
        AuditEventType.TaskCompleted => "task_completed",
        AuditEventType.TaskStatusChanged => "task_status_changed",
        AuditEventType.TaskCommented => "task_commented",
        AuditEventType.SubtaskChanged => "subtask_changed",
        AuditEventType.TaskCreated => "task_created",
        AuditEventType.TaskUpdated => "task_updated",
        AuditEventType.TaskDeleted => "task_deleted",
        AuditEventType.AnnouncementSent => "announcement_sent",
        AuditEventType.AnnouncementDeleted => "announcement_deleted",
        AuditEventType.InstitutionCreated => "institution_created",
        AuditEventType.InstitutionUpdated => "institution_updated",
        AuditEventType.InstitutionDeleted => "institution_deleted",
        AuditEventType.DepartmentCreated => "department_created",
        AuditEventType.DepartmentUpdated => "department_updated",
        AuditEventType.DepartmentDeleted => "department_deleted",
        AuditEventType.ChatMessageSent => "chat_message_sent",
        AuditEventType.ChatMessageUpdated => "chat_message_updated",
        AuditEventType.ChatMessageDeleted => "chat_message_deleted",
        AuditEventType.NoteCreated => "note_created",
        AuditEventType.NoteUpdated => "note_updated",
        AuditEventType.NoteDeleted => "note_deleted",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public static string ToApiValue(string? storedType) => storedType switch
    {
        "giris" => "login",
        "istifadeci_yarat" => "user_created",
        "parol_deyis" => "credentials_changed",
        "istifadeci_redakte" => "user_updated",
        "istifadeci_sil" => "user_deleted",
        "tapsirig_tamamla" => "task_completed",
        "tapsirig_status" => "task_status_changed",
        "tapsirig_serh" => "task_commented",
        "tapsirig_alt" => "subtask_changed",
        "tapsirig_yarat" => "task_created",
        "tapsirig_redakte" => "task_updated",
        "tapsirig_sil" => "task_deleted",
        "elan_gonder" => "announcement_sent",
        "elan_sil" => "announcement_deleted",
        "muessise_yarat" => "institution_created",
        "muessise_redakte" => "institution_updated",
        "muessise_sil" => "institution_deleted",
        "bolme_yarat" => "department_created",
        "bolme_redakte" => "department_updated",
        "bolme_sil" => "department_deleted",
        "mesaj" => "chat_message_sent",
        "mesaj_redakte" => "chat_message_updated",
        "mesaj_sil" => "chat_message_deleted",
        "qeyd_yarat" => "note_created",
        "qeyd_redakte" => "note_updated",
        "qeyd_sil" => "note_deleted",
        _ => storedType ?? string.Empty
    };
}
