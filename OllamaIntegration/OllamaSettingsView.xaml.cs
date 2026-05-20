using System.Windows;
using System.Windows.Controls;

namespace OllamaIntegration
{
    public partial class OllamaSettingsView : UserControl
    {
        private OllamaSettingsViewModel Vm => DataContext as OllamaSettingsViewModel;

        public OllamaSettingsView() => InitializeComponent();

        // ── Connection ────────────────────────────────────────────────────────
        private void TestConnection_Click(object sender, RoutedEventArgs e) =>
            Vm?.TestConnection();

        // ── Skill management ──────────────────────────────────────────────────
        private void AddSkill_Click(object sender, RoutedEventArgs e)
        {
            var skill = new Skill();
            var win = new SkillEditWindow(skill) { Owner = Window.GetWindow(this) };
            if (win.ShowDialog() == true)
            {
                Vm.Settings.Skills.Add(skill);
                Vm.SelectedSkill = skill;
            }
        }

        private void EditSkill_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedSkill == null) return;
            var win = new SkillEditWindow(Vm.SelectedSkill) { Owner = Window.GetWindow(this) };
            win.ShowDialog();   // changes applied in-place on Save
        }

        private void RemoveSkill_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedSkill == null || Vm.SelectedSkill.IsBuiltIn) return;
            Vm.Settings.Skills.Remove(Vm.SelectedSkill);
            Vm.SelectedSkill = null;
        }

        private void MoveUp_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedSkill == null) return;
            var idx = Vm.Settings.Skills.IndexOf(Vm.SelectedSkill);
            if (idx > 0) Vm.Settings.Skills.Move(idx, idx - 1);
        }

        private void MoveDown_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedSkill == null) return;
            var idx = Vm.Settings.Skills.IndexOf(Vm.SelectedSkill);
            if (idx < Vm.Settings.Skills.Count - 1)
                Vm.Settings.Skills.Move(idx, idx + 1);
        }
    }
}