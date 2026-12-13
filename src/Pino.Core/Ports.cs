namespace Pino.Core;

/// <summary>Ícones da área de trabalho (implementado no Windows via COM do Explorer).</summary>
public interface IDesktopIcons
{
    /// <summary>Lista vazia quando a área de trabalho não está disponível (ex.: Explorer reiniciando).</summary>
    IReadOnlyList<IconPosition> Read();
    void Apply(IReadOnlyList<IconMove> moves);
    /// <summary>Desliga "Organizar automaticamente" e "Alinhar ícones à grade".</summary>
    void DisableAutoArrange();
}

public interface IDisplayReader
{
    DisplayConfig Current();
}
