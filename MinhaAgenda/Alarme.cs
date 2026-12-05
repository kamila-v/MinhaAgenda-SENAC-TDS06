using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MinhaAgenda;

// Opções de alarme (antecedência em relação ao início do item).
public static class Alarmes
{
    public const string SemAlarme = "Sem alarme";

    public static readonly IReadOnlyList<(string Texto, TimeSpan Antecedencia)> Opcoes = new List<(string, TimeSpan)>
    {
        ("5 minutos antes",  TimeSpan.FromMinutes(5)),
        ("15 minutos antes", TimeSpan.FromMinutes(15)),
        ("1 hora antes",     TimeSpan.FromHours(1)),
        ("1 dia antes",      TimeSpan.FromDays(1))
    };

    // Devolve null quando o texto é "Sem alarme" ou desconhecido.
    public static TimeSpan? ObterAntecedencia(string texto)
    {
        foreach (var opcao in Opcoes)
        {
            if (opcao.Texto == texto)
                return opcao.Antecedencia;
        }

        return null;
    }
}