namespace OlympusGuard.App.Build6;

public static class HelpContent
{
    public const string Product="OlympusGuard";
    public const string Author="L A Botelho";
    public const string Version="Build 8 LAB";
    public const string Disclaimer="OlympusGuard não é um antivírus e não detecta ameaças. Os inventários e hashes não comprovam segurança. O estado do Microsoft Defender é apenas consultado.";
    public static IReadOnlyList<string> Lines {get;}=Array.AsReadOnly(new[]{
        "Central de Segurança — consulta o estado do Defender e mostra CPU, RAM e espaço ocupado no disco do Windows.",
        "Varredura Rápida — abre o inventário local de Downloads e Documentos.",
        "Iniciar inventário SHA-256 — lista arquivos acessíveis, tamanho e hash, sem alterar arquivos.",
        "Varredura Completa — abre o inventário de Downloads, Documentos, Desktop e Imagens.",
        "Iniciar inventário completo — lê arquivos locais acessíveis e apresenta totais, hashes e progresso.",
        "Cancelar — solicita interrupção do inventário em andamento.",
        "Histórico — consulta os resumos locais das varreduras concluídas.",
        "Atualizar — relê os resumos do histórico.",
        "Quarentena — consulta os registros existentes, sem mover ou remover arquivos.",
        "Restaurar — Em breve; restauração de quarentena desabilitada.",
        "Ferramentas — abre três consultas somente leitura.",
        "Limpar Temp — consulta tamanho dos arquivos temporários, sem exclusão.",
        "Info do Sistema — mostra informações locais do Windows.",
        "Verificar Updates do Windows — consulta o Defender e o catálogo local offline; não garante atualização pela internet.",
        "Relatórios — soma os resumos registrados e mostra a última varredura.",
        "Exportar Relatório CSV — salva os quatro campos de resumo em arquivo local novo escolhido pelo usuário.",
        "Backup Local — abre as operações de cópia e integridade do banco.",
        "Criar Backup — cria uma cópia consistente do SQLite em um novo arquivo local.",
        "Verificar Integridade — consulta quick_check e integrity_check sem alterar o banco.",
        "Restaurar Config Padrão — após confirmação, salva música ligada e volume de 12%.",
        "Sim — confirma a restauração das preferências musicais.",
        "Não — cancela a restauração sem modificar preferências.",
        "Configurações — abre os dois controles musicais.",
        "Música — liga ou desliga a reprodução ambiente.",
        "Volume — alterna entre baixo (12%) e alto (25%).",
        "Jogos — abre a sala Classics 03 LAB em processo separado, com catálogo externo; não instala jogos.",
        "Voltar — fecha a janela auxiliar e retorna à janela anterior.",
        "Ajuda / Sobre — mostra este guia fixo, a autoria e a versão.",
        "Minimizar — minimiza a janela.",
        "Maximizar / Restaurar tamanho — alterna o tamanho da janela.",
        "Fechar — fecha a janela atual."
    });
}
