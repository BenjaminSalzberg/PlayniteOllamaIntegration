using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace OllamaIntegration
{
    public class NullToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type t, object p, CultureInfo c) =>
            value != null;

        public object ConvertBack(object value, Type t, object p, CultureInfo c) =>
            throw new NotImplementedException();
    }
    public partial class OllamaSettingsView : UserControl
    {
        // 'as' casts always return nullable — reflected in the return type.
        private OllamaSettingsViewModel? Vm => DataContext as OllamaSettingsViewModel;

        public OllamaSettingsView() => InitializeComponent();

        // ── Connection ────────────────────────────────────────────────────────
        private void TestConnection_Click(object sender, RoutedEventArgs e) =>
            Vm?.TestConnection();

        // ── Skill management ──────────────────────────────────────────────────
        private void AddSkill_Click(object sender, RoutedEventArgs e)
        {
            var vm = Vm;
            if (vm == null) return;

            var skill = new Skill();
            var win = new SkillEditWindow(skill) { Owner = Window.GetWindow(this) };
            if (win.ShowDialog() == true)
            {
                vm.Settings.Skills.Add(skill);
                vm.SelectedSkill = skill;
            }
        }

        private void EditSkill_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedSkill == null) return;
            var win = new SkillEditWindow(Vm.SelectedSkill) { Owner = Window.GetWindow(this) };
            win.ShowDialog();
        }

        private void RemoveSkill_Click(object sender, RoutedEventArgs e)
        {
            var vm = Vm;
            if (vm?.SelectedSkill == null || vm.SelectedSkill.IsBuiltIn) return;
            vm.Settings.Skills.Remove(vm.SelectedSkill);
            vm.SelectedSkill = null;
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