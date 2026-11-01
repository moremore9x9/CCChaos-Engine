namespace CCChaos.Engine.Scenes;

/// <summary>
/// O jogo implementa suas cenas. Enter prepara a ativação; Exit encerra uma ativação bem-sucedida;
/// Dispose libera recursos próprios mesmo se Enter falhar parcialmente. Assets emprestados não são descartados.
/// O gerenciador passa a possuir a cena quando aceita RequestChange.
/// </summary>
public interface IScene : IDisposable
{
    void Enter();
    void Exit();
    void Update(TimeSpan elapsed);
    void Draw();
}
