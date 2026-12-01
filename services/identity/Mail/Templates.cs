namespace Ayence.Identity.Mail;

public static class Templates
{
    public static string Normalize(string? lang) => lang?.StartsWith("fr", StringComparison.OrdinalIgnoreCase) == true ? "fr" : "en";

    public static EmailMessage PasswordReset(string to, string name, string link, string lang, string brand) => Normalize(lang) == "fr"
        ? new EmailMessage(to, $"Réinitialiser votre mot de passe {brand}",
            $"""
            Bonjour {name},

            Quelqu'un a demandé à réinitialiser le mot de passe de ce compte {brand}. Si c'est vous, ouvrez ce lien dans les 2 heures :

            {link}

            Si ce n'est pas vous, ignorez cet e-mail : votre mot de passe reste inchangé.

            {brand}
            """)
        : new EmailMessage(to, $"Reset your {brand} password",
            $"""
            Hi {name},

            Someone asked to reset the password for your {brand} account. If that was you, open this link within 2 hours:

            {link}

            If it was not you, ignore this email. Your password stays as it is.

            {brand}
            """);

    public static EmailMessage SignsInWithGoogle(string to, string name, string loginLink, string lang, string brand) => Normalize(lang) == "fr"
        ? new EmailMessage(to, $"Ce compte {brand} se connecte avec Google",
            $"""
            Bonjour {name},

            Quelqu'un a demandé à réinitialiser le mot de passe de ce compte {brand}. Ce compte n'a pas de mot de passe : il se connecte avec Google. Ouvrez la page de connexion et choisissez « Continuer avec Google » :

            {loginLink}

            Pour ajouter un mot de passe, connectez-vous puis allez dans Paramètres. Si ce n'est pas vous, ignorez cet e-mail.

            {brand}
            """)
        : new EmailMessage(to, $"Your {brand} account signs in with Google",
            $"""
            Hi {name},

            Someone asked to reset the password for your {brand} account. This account has no password: it signs in with Google. Open the sign-in page and choose "Continue with Google":

            {loginLink}

            To add a password, sign in and go to Settings. If this was not you, ignore this email.

            {brand}
            """);

    public static EmailMessage VerifyEmail(string to, string name, string link, string lang, string brand) => Normalize(lang) == "fr"
        ? new EmailMessage(to, $"Confirmez votre e-mail pour {brand}",
            $"""
            Bonjour {name},

            Confirmez que cette adresse est bien la vôtre en ouvrant ce lien :

            {link}

            Si vous n'avez pas créé de compte sur {brand}, ignorez cet e-mail.

            {brand}
            """)
        : new EmailMessage(to, $"Confirm your email for {brand}",
            $"""
            Hi {name},

            Confirm this address is yours by opening this link:

            {link}

            If you did not create an account on {brand}, ignore this email.

            {brand}
            """);
}
