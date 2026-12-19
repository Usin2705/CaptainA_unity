namespace SaySuomi.CoreTypes
{
    /// <summary>The kind of request to send. Only the Legacy scripts use this.</summary>
    public enum POSTType
    {
        MDD_TASK,
        LLM_TASK,
        PuheNumero_TASK,
        ASA_CONSENT,
        ASA_TASK,
        USER_ASA_FEEDBACK,
        ASA_PROFILE,
        ASA_SET_LEVEL,
        DATA_DEL_REQUEST,
        OTHER,
    }
}
