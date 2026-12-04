using PapelariaApp.Data;

namespace PapelariaApp.UI;

public sealed class LoginForm : Form
{
    private readonly AuthDao _authDao = new();
    private readonly TextBox _username = UiStyles.TextInput();
    private readonly TextBox _password = UiStyles.TextInput(password: true);

    public LoginForm()
    {
        Text = "Papelaria | Acesso";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(420, 470);
        Size = new Size(480, 520);
        BackColor = UiStyles.Canvas;
        Font = new Font("Segoe UI", 10);
        BuildLayout();
    }

    private void BuildLayout()
    {
        var card = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 8,
            Width = 360,
            Height = 390,
            BackColor = Color.White,
            Padding = new Padding(24),
            Anchor = AnchorStyles.None
        };
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = UiStyles.Heading("Papelaria", 24);
        title.ForeColor = UiStyles.Accent;
        title.AutoSize = false;
        title.Dock = DockStyle.Fill;
        title.TextAlign = ContentAlignment.MiddleLeft;
        title.Margin = new Padding(4, 2, 4, 2);
        var subtitle = new Label { Text = "Entre para acessar o sistema", AutoSize = true, ForeColor = UiStyles.Muted };
        var userLabel = new Label { Text = "Usuário", AutoSize = true, ForeColor = UiStyles.Ink };
        var passwordLabel = new Label { Text = "Senha", AutoSize = true, ForeColor = UiStyles.Ink };
        _username.Dock = DockStyle.Fill;
        _password.Dock = DockStyle.Fill;
        var login = UiStyles.Button("Entrar", primary: true);
        login.Dock = DockStyle.Fill;
        login.Click += (_, _) => SignIn();
        _password.KeyDown += (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
                SignIn();
        };

        card.Controls.Add(title, 0, 0);
        card.Controls.Add(subtitle, 0, 1);
        card.Controls.Add(userLabel, 0, 2);
        card.Controls.Add(_username, 0, 3);
        card.Controls.Add(passwordLabel, 0, 4);
        card.Controls.Add(_password, 0, 5);
        card.Controls.Add(login, 0, 6);
        Controls.Add(card);
        Resize += (_, _) => card.Location = new Point((ClientSize.Width - card.Width) / 2, (ClientSize.Height - card.Height) / 2);
        card.Location = new Point((ClientSize.Width - card.Width) / 2, (ClientSize.Height - card.Height) / 2);
    }

    private void SignIn()
    {
        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrEmpty(_password.Text))
        {
            MessageBox.Show("Informe o usuário e a senha.", "Validação", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _authDao.EnsureInitialAdmin();
            var user = _authDao.Authenticate(_username.Text, _password.Text);
            if (user is null)
            {
                MessageBox.Show("Usuário ou senha inválidos, ou usuário inativo.", "Acesso negado",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Hide();
            using var main = new MainForm(user);
            main.ShowDialog(this);
            if (main.LoggedOut)
            {
                _password.Clear();
                Show();
                Activate();
                _username.Focus();
                return;
            }
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Não foi possível conectar ao banco de dados.\n\n{exception.Message}",
                "Erro de conexão", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
