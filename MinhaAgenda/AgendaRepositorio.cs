using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MinhaAgenda;

// Guarda os itens em memória e avisa as telas quando algo muda.
// Quando houver banco de dados, só esta classe precisa ser trocada.
public static class AgendaRepositorio
{
    private static readonly List<ItemCalendario> _itens = DadosFicticios.Criar();

    // Disparado após adicionar/atualizar (recebe o item) ou remover (recebe null).
    public static event Action<ItemCalendario?>? Alterado;

    public static List<ItemCalendario> ObterPorDia(DateTime data)
        => _itens.Where(i => i.Data.Date == data.Date).OrderBy(i => i.Hora).ToList();

    // Próximos alarmes ainda não disparados, em ordem de horário (usado pelo botão Lembretes).
    public static List<ItemCalendario> ObterLembretesFuturos(int quantidade)
        => _itens
            .Where(i => i.HorarioDoAlarme is { } horario && horario >= DateTime.Now)
            .OrderBy(i => i.HorarioDoAlarme)
            .Take(quantidade)
            .ToList();

    public static void Adicionar(ItemCalendario item)
    {
        _itens.Add(item);
        Alterado?.Invoke(item);
    }

    public static void Atualizar(ItemCalendario item)
    {
        int indice = _itens.FindIndex(i => i.Id == item.Id);
        if (indice < 0)
            throw new InvalidOperationException("Item não encontrado.");

        _itens[indice] = item;
        Alterado?.Invoke(item);
    }

    // Devolve false se o item não existir.
    public static bool Remover(Guid id)
    {
        int removidos = _itens.RemoveAll(i => i.Id == id);
        if (removidos == 0)
            return false;

        Alterado?.Invoke(null);
        return true;
    }
}