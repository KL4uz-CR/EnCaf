using System.Globalization;

namespace EnCaf;

internal enum TextKey
{
    Settings,
    Diagnostics,
    DiagnosticSession,
    DiagnosticApi,
    DiagnosticSystem,
    DiagnosticDisplay,
    DiagnosticBattery,
    DiagnosticSuccess,
    DiagnosticFailure,
    DiagnosticNone,
    DiagnosticYes,
    DiagnosticNo,
    DiagnosticNote,
    About,
    AboutDescription,
    Close,
    Language,
    Theme,
    System,
    Light,
    Dark,
    KeepDisplay,
    PauseBattery,
    Notify,
    Startup,
    StartActive,
    Save,
    Cancel,
    SaveError,
    OpenError,
    Duration,
    Minutes,
    Hour,
    Hours,
    Unlimited,
    Until,
    InvalidTime,
    InvalidTime12,
    TogglePeriod,
    ClockFormat,
    PreviousHour,
    NextHour,
    PreviousTenMinutes,
    NextTenMinutes,
    Activate,
    Deactivate,
    Open,
    Exit,
    PowerError,
    Inactive,
    Paused,
    Indefinite,
    Remaining,
    Expired,
    ExpiryError
}

internal sealed class UiText
{
    public static readonly string[] LanguageCodes = ["en", "es", "pt-BR"];
    public static readonly string[] LanguageNames = ["English", "Español", "Português (Brasil)"];

    private static readonly Dictionary<TextKey, (string English, string Spanish, string Portuguese)> Translations = new()
    {
        [TextKey.Diagnostics] = ("Diagnostics", "Diagnóstico", "Diagnóstico"),
        [TextKey.DiagnosticSession] = ("Session", "Sesión", "Sessão"),
        [TextKey.DiagnosticApi] = ("Windows API result", "Resultado de la API de Windows", "Resultado da API do Windows"),
        [TextKey.DiagnosticSystem] = ("Keep-awake request recorded", "Solicitud de mantener el equipo despierto registrada", "Solicitação para manter o computador ativo registrada"),
        [TextKey.DiagnosticDisplay] = ("Screen-on request recorded", "Solicitud de mantener la pantalla encendida registrada", "Solicitação para manter a tela ligada registrada"),
        [TextKey.DiagnosticBattery] = ("Paused on battery", "Pausa por batería", "Pausa ao usar bateria"),
        [TextKey.DiagnosticSuccess] = ("Accepted by API", "Aceptada por la API", "Aceita pela API"),
        [TextKey.DiagnosticFailure] = ("Last change failed", "Falló el último cambio", "A última alteração falhou"),
        [TextKey.DiagnosticNone] = ("No active request", "Sin solicitud activa", "Sem solicitação ativa"),
        [TextKey.DiagnosticYes] = ("Yes", "Sí", "Sim"),
        [TextKey.DiagnosticNo] = ("No", "No", "Não"),
        [TextKey.DiagnosticNote] = ("The recorded requests reflect what EnCaf last applied successfully. Windows can still enforce power and lock policies.", "Las solicitudes registradas reflejan el último estado que EnCaf aplicó correctamente. Windows puede seguir aplicando sus políticas de energía y bloqueo.", "As solicitações registradas refletem o último estado que o EnCaf aplicou com sucesso. O Windows ainda pode aplicar suas políticas de energia e bloqueio."),
        [TextKey.Settings] = ("Settings", "Ajustes", "Configurações"),
        [TextKey.About] = ("About", "Acerca de", "Sobre"),
        [TextKey.AboutDescription] = ("Keep your Windows PC awake.", "Mantén despierto tu equipo.", "Mantenha seu computador ativo."),
        [TextKey.Close] = ("Close", "Cerrar", "Fechar"),
        [TextKey.Language] = ("Language", "Idioma", "Idioma"),
        [TextKey.Theme] = ("Theme", "Tema", "Tema"),
        [TextKey.System] = ("Use Windows theme", "Usar el tema de Windows", "Usar o tema do Windows"),
        [TextKey.Light] = ("Light", "Claro", "Claro"),
        [TextKey.Dark] = ("Dark", "Oscuro", "Escuro"),
        [TextKey.KeepDisplay] = ("Keep display on", "Mantener la pantalla encendida", "Manter a tela ligada"),
        [TextKey.PauseBattery] = ("Pause on battery", "Pausar al usar batería", "Pausar ao usar a bateria"),
        [TextKey.Notify] = ("Notify when a session ends", "Avisar al terminar una sesión", "Notificar ao terminar uma sessão"),
        [TextKey.Startup] = ("Start with Windows", "Iniciar con Windows", "Iniciar com o Windows"),
        [TextKey.StartActive] = ("Start in EnCaf mode", "Iniciar en modo EnCaf", "Iniciar no modo EnCaf"),
        [TextKey.Save] = ("Save", "Guardar", "Salvar"),
        [TextKey.Cancel] = ("Cancel", "Cancelar", "Cancelar"),
        [TextKey.SaveError] = ("Could not save settings.", "No se pudieron guardar los ajustes.", "Não foi possível salvar as configurações."),
        [TextKey.OpenError] = ("Could not open settings.", "No se pudieron abrir los ajustes.", "Não foi possível abrir as configurações."),
        [TextKey.Duration] = ("Session duration", "Duración de la sesión", "Duração da sessão"),
        [TextKey.Minutes] = ("{0} min", "{0} min", "{0} min"),
        [TextKey.Hour] = ("1 hour", "1 hora", "1 hora"),
        [TextKey.Hours] = ("{0} hours", "{0} horas", "{0} horas"),
        [TextKey.Unlimited] = ("Unlimited", "Sin límite", "Sem limite"),
        [TextKey.Until] = ("Keep awake until", "Activo hasta", "Ativo até"),
        [TextKey.InvalidTime] = ("Enter a time in 24-hour format, such as 18:30.", "Escribe una hora en formato de 24 horas, por ejemplo 18:30.", "Digite um horário no formato de 24 horas, por exemplo 18:30."),
        [TextKey.InvalidTime12] = ("Enter a time with AM or PM, such as 6:30 PM.", "Escribe una hora con AM o PM, por ejemplo 6:30 PM.", "Digite um horário com AM ou PM, por exemplo 6:30 PM."),
        [TextKey.TogglePeriod] = ("Switch between AM and PM", "Alternar entre AM y PM", "Alternar entre AM e PM"),
        [TextKey.ClockFormat] = ("Time format", "Formato de hora", "Formato de hora"),
        [TextKey.PreviousHour] = ("Subtract one hour", "Restar una hora", "Subtrair uma hora"),
        [TextKey.NextHour] = ("Add one hour", "Sumar una hora", "Adicionar uma hora"),
        [TextKey.PreviousTenMinutes] = ("Subtract ten minutes", "Restar diez minutos", "Subtrair dez minutos"),
        [TextKey.NextTenMinutes] = ("Add ten minutes", "Sumar diez minutos", "Adicionar dez minutos"),
        [TextKey.Activate] = ("Activate EnCaf", "Activar EnCaf", "Ativar EnCaf"),
        [TextKey.Deactivate] = ("Switch to DeCaf", "Cambiar a DeCaf", "Mudar para DeCaf"),
        [TextKey.Open] = ("Open EnCaf", "Abrir EnCaf", "Abrir EnCaf"),
        [TextKey.Exit] = ("Exit", "Salir", "Sair"),
        [TextKey.PowerError] = ("Power request failed", "Error en la solicitud de energía", "Falha na solicitação de energia"),
        [TextKey.Inactive] = ("DeCaf · Normal power", "DeCaf · Energía normal", "DeCaf · Energia normal"),
        [TextKey.Paused] = ("Paused · On battery", "En pausa · Con batería", "Em pausa · Na bateria"),
        [TextKey.Indefinite] = ("EnCaf · Indefinite", "EnCaf · Indefinido", "EnCaf · Indefinido"),
        [TextKey.Remaining] = ("EnCaf · {0} remaining", "EnCaf · Quedan {0}", "EnCaf · Restam {0}"),
        [TextKey.Expired] = ("Session ended. Normal Windows power settings restored.", "Sesión terminada. Se restauraron los ajustes de energía de Windows.", "Sessão encerrada. As configurações de energia do Windows foram restauradas."),
        [TextKey.ExpiryError] = ("Session ended. Exit EnCaf to release the power request.", "Sesión terminada. Sal de EnCaf para liberar la solicitud de energía.", "Sessão encerrada. Saia do EnCaf para liberar a solicitação de energia."),
    };

    public int LanguageIndex { get; }

    public UiText(string? language)
    {
        int selected = Array.IndexOf(LanguageCodes, language);
        var windowsLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        LanguageIndex = selected >= 0 ? selected : windowsLanguage switch
        {
            "es" => 1,
            "pt" => 2,
            _ => 0
        };
    }

    public string this[TextKey key]
    {
        get
        {
            var value = Translations[key];
            return LanguageIndex switch
            {
                1 => value.Spanish,
                2 => value.Portuguese,
                _ => value.English
            };
        }
    }

    public string Format(TextKey key, object value) =>
        string.Format(CultureInfo.CurrentCulture, this[key], value);

    public string Duration(int minutes) => minutes switch
    {
        < 60 => Format(TextKey.Minutes, minutes),
        60 => this[TextKey.Hour],
        _ => Format(TextKey.Hours, minutes / 60)
    };
}
