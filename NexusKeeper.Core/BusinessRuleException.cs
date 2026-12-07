namespace NexusKeeper.Core;

/// <summary>Ошибка бизнес-правил: текст предназначен для показа пользователю.</summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}
