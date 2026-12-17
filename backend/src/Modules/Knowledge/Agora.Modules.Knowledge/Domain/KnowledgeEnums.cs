namespace Agora.Modules.Knowledge.Domain;

public enum KnowledgeDocumentStatus
{
    Pending = 0,
    Processing = 1,
    Ready = 2,
    Failed = 3,
}

public enum KnowledgeSourceType
{
    UserUpload = 0,
}

public enum KnowledgePrivacy
{
    Private = 0,
}
