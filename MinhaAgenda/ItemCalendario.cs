namespace MinhaAgenda;

public enum PrioridadeItem
{
    Baixa,
    Media,
    Alta
}

// Item exibido no calendário (tarefa ou evento). Só em memória, sem banco de dados.
public class ItemCalendario
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Titulo { get; init; } = string.Empty;
    public string Descricao { get; init; } = string.Empty;
    public DateTime Data { get; init; }
    public TimeSpan Hora { get; init; }
    public bool EhEvento { get; init; }
    public PrioridadeItem Prioridade { get; init; } = PrioridadeItem.Media; // usada só em tarefas
    public string Alarme { get; init; } = Alarmes.SemAlarme;

    // Data + hora de início do item
    public DateTime Inicio => Data.Date + Hora;

    // Quando o alarme dispara (null se não houver alarme)
    public DateTime? HorarioDoAlarme
    {
        get
        {
            var antecedencia = Alarmes.ObterAntecedencia(Alarme);
            return antecedencia is null ? null : Inicio - antecedencia.Value;
        }
    }
}

// Dados fictícios, gerados em relação ao mês atual para sempre aparecerem na tela.
public static class DadosFicticios
{
    public static List<ItemCalendario> Criar()
    {
        var hoje = DateTime.Today;
        var mes = new DateTime(hoje.Year, hoje.Month, 1);
        var lista = new List<ItemCalendario>();

        void Evento(DateTime data, string hora, string titulo, string descricao, string alarme = "15 minutos antes")
            => lista.Add(new ItemCalendario
            {
                Data = data,
                Hora = TimeSpan.Parse(hora),
                Titulo = titulo,
                Descricao = descricao,
                EhEvento = true,
                Alarme = alarme
            });

        void Tarefa(DateTime data, string hora, string titulo, PrioridadeItem prioridade,
                    string descricao, string alarme = "15 minutos antes")
            => lista.Add(new ItemCalendario
            {
                Data = data,
                Hora = TimeSpan.Parse(hora),
                Titulo = titulo,
                Descricao = descricao,
                Prioridade = prioridade,
                Alarme = alarme
            });

        DateTime Dia(int numero) => mes.AddDays(numero - 1);

        // Hoje
        Evento(hoje, "08:30", "Reunião com orientador",
            "Alinhar a entrega final do Projeto Integrador e tirar dúvidas sobre o relatório.", "1 hora antes");
        Tarefa(hoje, "10:00", "Entregar Projeto Integrador", PrioridadeItem.Alta,
            "Enviar o relatório final e o protótipo no portal do aluno.", "1 hora antes");
        Tarefa(hoje, "14:00", "Estudar testes de software", PrioridadeItem.Media,
            "Revisar testes unitários e testes de integração.");
        Tarefa(hoje, "19:00", "Revisar relatório", PrioridadeItem.Baixa,
            "Ler o relatório uma última vez e corrigir erros de digitação.", "Sem alarme");

        // Outros dias do mês atual
        Evento(Dia(1), "20:00", "Aula ao vivo", "Aula ao vivo de Engenharia de Software pelo portal.");
        Tarefa(Dia(2), "18:00", "Organizar anotações", PrioridadeItem.Baixa, "Separar as anotações por disciplina.");
        Tarefa(Dia(5), "19:30", "Prova de Banco de Dados", PrioridadeItem.Media, "Revisar modelagem e comandos SQL.", "1 dia antes");
        Evento(Dia(8), "20:00", "Aula ao vivo", "Aula ao vivo de Banco de Dados.");
        Tarefa(Dia(10), "09:00", "Seminário", PrioridadeItem.Alta, "Apresentação em grupo de 15 minutos.", "1 hora antes");
        Tarefa(Dia(10), "21:00", "Ler artigo", PrioridadeItem.Baixa, "Artigo sobre testes automatizados.", "Sem alarme");
        Tarefa(Dia(14), "16:00", "Estudar QA", PrioridadeItem.Media, "Conceitos de plano de testes e casos de teste.");
        Evento(Dia(17), "20:00", "Aula ao vivo", "Aula ao vivo de Programação.");
        Tarefa(Dia(17), "23:00", "Entrega parcial", PrioridadeItem.Alta, "Enviar a versão parcial do projeto.", "1 dia antes");
        Tarefa(Dia(21), "17:00", "Organizar notas", PrioridadeItem.Baixa, "Atualizar a planilha de notas.");
        Evento(Dia(24), "20:00", "Jantar em família", "Jantar com a família.", "1 hora antes");
        Tarefa(Dia(28), "10:00", "Planejar o próximo mês", PrioridadeItem.Media, "Definir metas e prazos do próximo mês.");

        // Mês anterior e próximo (para testar a navegação)
        Tarefa(mes.AddMonths(-1).AddDays(14), "15:00", "Estudar para a prova", PrioridadeItem.Media, "Resumo dos capítulos 1 a 3.");
        Evento(mes.AddMonths(1).AddDays(5), "19:00", "Início das aulas", "Primeira aula do novo módulo.");
        Tarefa(mes.AddMonths(1).AddDays(11), "12:00", "Entregar relatório", PrioridadeItem.Alta, "Relatório da disciplina de testes.", "1 dia antes");

        return lista;
    }
}