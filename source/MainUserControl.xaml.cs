using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AlibreX;
using Microsoft.Scripting;
using Microsoft.Scripting.Hosting;
using Microsoft.Win32;
using ICSharpCode.AvalonEdit.CodeCompletion;

namespace AlibrePythonShell
{
    public partial class MainUserControl : UserControl
    {
        private IADSession _rootIn;
        private string currentFileName;
        private string _lastCompletionPrefix;
        private int _completionCycleIndex;

        public MainUserControl()
        {
            Initialized += new EventHandler(MainWindow_Initialized);
            InitializeComponent();

            // Attach event handlers for editor command list
            openButton.MouseLeftButtonUp += (s, e) => openFileClick(s, e);
            saveButton.MouseLeftButtonUp += (s, e) => saveFileClick(s, e);
            undoButton.MouseLeftButtonUp += (s, e) => ExecuteCommand(System.Windows.Input.ApplicationCommands.Undo);
            redoButton.MouseLeftButtonUp += (s, e) => ExecuteCommand(System.Windows.Input.ApplicationCommands.Redo);
            cutButton.MouseLeftButtonUp += (s, e) => ExecuteCommand(System.Windows.Input.ApplicationCommands.Cut);
            copyButton.MouseLeftButtonUp += (s, e) => ExecuteCommand(System.Windows.Input.ApplicationCommands.Copy);
            pasteButton.MouseLeftButtonUp += (s, e) => ExecuteCommand(System.Windows.Input.ApplicationCommands.Paste);
            wordWrapButton.MouseLeftButtonUp += (s, e) => textEditor.WordWrap = !textEditor.WordWrap;
            lineNumbersButton.MouseLeftButtonUp += (s, e) => textEditor.ShowLineNumbers = !textEditor.ShowLineNumbers;
            endOfLineButton.MouseLeftButtonUp += (s, e) => textEditor.Options.ShowEndOfLine = !textEditor.Options.ShowEndOfLine;
            runButton.MouseLeftButtonUp += (s, e) => runClick(s, e);

            // Attach event handlers for console command list
            clearConsoleButton.MouseLeftButtonUp += (s, e) => ClearConsole();

            // Attach event handler for console completion list selection
            consoleCompletionList.SelectionChanged += ConsoleCompletionList_SelectionChanged;

            textEditor.KeyDown += new KeyEventHandler(textEditor_PreviewKeyDown);
            console.Pad.Host.ConsoleCreated += new PythonConsoleControl.ConsoleCreatedEventHandler(Host_ConsoleCreated);
        }

        void ConsoleCompletionList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (consoleCompletionList.SelectedItem != null && consoleCompletionList.SelectedIndex >= 0)
            {
                string selectedText = consoleCompletionList.SelectedItem.ToString();

                // Get the current line to find what to replace
                var textArea = console.Pad.Control.TextArea;
                if (textArea != null)
                {
                    // Get the current line text
                    var line = textArea.Document.GetLineByNumber(textArea.Caret.Line);
                    string lineText = textArea.Document.GetText(line);

                    // Find the start of the word being completed
                    int caretColumn = textArea.Caret.Column - 1;
                    int wordStart = caretColumn;

                    // Move back to find the start of the current word
                    while (wordStart > 0 && (char.IsLetterOrDigit(lineText[wordStart - 1]) || lineText[wordStart - 1] == '_'))
                    {
                        wordStart--;
                    }

                    // Calculate the offset from the start of the line
                    int replaceOffset = line.Offset + wordStart;
                    int replaceLength = caretColumn - wordStart;

                    // Replace the partial word with the selected completion
                    textArea.Document.Replace(replaceOffset, replaceLength, selectedText);

                    // Move caret to end of inserted text
                    textArea.Caret.Offset = replaceOffset + selectedText.Length;
                }

                // Clear selection after insertion
                consoleCompletionList.SelectedIndex = -1;
            }
        }

        void ExecuteCommand(System.Windows.Input.ICommand command)
        {
            if (command.CanExecute(null))
            {
                command.Execute(null);
            }
        }

        void ClearConsole()
        {
            // Get the current prompt line
            int totalLines = console.Pad.Control.Document.LineCount;
            if (totalLines > 1)
            {
                // Remove all lines except the last one (which contains the prompt)
                int endOffset = console.Pad.Control.Document.GetLineByNumber(totalLines - 1).Offset;
                if (endOffset > 0)
                {
                    console.Pad.Control.Document.Remove(0, endOffset);
                }
            }
        }

        public void SetSession(IADSession session)
        {
            _rootIn = session;
        }

        void Host_ConsoleCreated(object sender, EventArgs e)
        {
            console.Pad.Console.ConsoleInitialized += new PythonConsoleControl.ConsoleInitializedEventHandler(Console_ConsoleInitialized);
        }

        void Console_ConsoleInitialized(object sender, EventArgs e)
        {
            string assemblyLocation = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string assemblyPath = System.IO.Path.GetDirectoryName(assemblyLocation);

            ICollection<string> paths = console.Pad.Console.ScriptScope.Engine.GetSearchPaths();
            paths.Add(assemblyPath);
            console.Pad.Console.ScriptScope.Engine.SetSearchPaths(paths);

            string startupScipt = "import IronPythonConsole";
            ScriptSource scriptSource = console.Pad.Console.ScriptScope.Engine.CreateScriptSourceFromString(startupScipt, SourceCodeKind.Statements);
            try
            {
                scriptSource.Execute();
            }
            catch { }

            console.Pad.Console.ScriptScope.SetVariable("cs", _rootIn);

            // Enable external completion list and wire up event
            var pythonTextEditor = console.Pad.TextEditor;
            if (pythonTextEditor != null)
            {
                pythonTextEditor.UseExternalCompletionList = true;
                pythonTextEditor.CompletionDataAvailable += PythonTextEditor_CompletionDataAvailable;

                // Add TAB key handler for external completion list
                console.Pad.Control.TextArea.PreviewKeyDown += ConsoleTextArea_PreviewKeyDown;
            }
        }

        void ConsoleTextArea_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Tab && consoleCompletionList.Items.Count > 0)
            {
                // Get the partial word being typed
                var textArea = console.Pad.Control.TextArea;
                var line = textArea.Document.GetLineByNumber(textArea.Caret.Line);
                string lineText = textArea.Document.GetText(line);

                int caretColumn = textArea.Caret.Column - 1;
                int wordStart = caretColumn;

                // Find the start of the current word
                while (wordStart > 0 && (char.IsLetterOrDigit(lineText[wordStart - 1]) || lineText[wordStart - 1] == '_'))
                {
                    wordStart--;
                }

                string currentWord = lineText.Substring(wordStart, caretColumn - wordStart);

                // Build list of matching completions (by first letter)
                string firstLetter = currentWord.Length > 0 ? currentWord.Substring(0, 1) : "";
                var matchingCompletions = new List<string>();

                foreach (var item in consoleCompletionList.Items)
                {
                    string itemText = item.ToString();
                    if (firstLetter.Length == 0 || itemText.StartsWith(firstLetter, StringComparison.OrdinalIgnoreCase))
                    {
                        matchingCompletions.Add(itemText);
                    }
                }

                if (matchingCompletions.Count > 0)
                {
                    string selectedCompletion;

                    // Check if current word exactly matches a completion (cycling mode)
                    int currentIndex = matchingCompletions.FindIndex(c => c.Equals(currentWord, StringComparison.Ordinal));

                    if (currentIndex >= 0)
                    {
                        // Current word is a complete match, cycle to next
                        if (_lastCompletionPrefix == firstLetter)
                        {
                            _completionCycleIndex = (currentIndex + 1) % matchingCompletions.Count;
                        }
                        else
                        {
                            _completionCycleIndex = (currentIndex + 1) % matchingCompletions.Count;
                            _lastCompletionPrefix = firstLetter;
                        }
                        selectedCompletion = matchingCompletions[_completionCycleIndex];
                    }
                    else
                    {
                        // Partial match - find first completion that starts with current word
                        selectedCompletion = matchingCompletions.FirstOrDefault(c =>
                            c.StartsWith(currentWord, StringComparison.OrdinalIgnoreCase)) ?? matchingCompletions[0];
                        _lastCompletionPrefix = firstLetter;
                        _completionCycleIndex = matchingCompletions.IndexOf(selectedCompletion);
                    }

                    // Replace the current word with the selected completion
                    int replaceOffset = line.Offset + wordStart;
                    int replaceLength = caretColumn - wordStart;
                    textArea.Document.Replace(replaceOffset, replaceLength, selectedCompletion);
                    textArea.Caret.Offset = replaceOffset + selectedCompletion.Length;
                    e.Handled = true;
                }
            }
        }

        void PythonTextEditor_CompletionDataAvailable(ICompletionData[] completions)
        {
            consoleCompletionList.Items.Clear();
            foreach (var completion in completions)
            {
                consoleCompletionList.Items.Add(completion.Text);
            }
        }

        void MainWindow_Initialized(object sender, EventArgs e)
        {
            textEditor.KeyDown += new KeyEventHandler(textEditor_PreviewKeyDown);
            console.Pad.Host.ConsoleCreated += new PythonConsoleControl.ConsoleCreatedEventHandler(Host_ConsoleCreated);
        }

        void openFileClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.CheckFileExists = true;
            if (dlg.ShowDialog() ?? false)
            {
                currentFileName = dlg.FileName;
                textEditor.Load(currentFileName);
            }
        }

        void saveFileClick(object sender, EventArgs e)
        {
            if (currentFileName == null)
            {
                SaveFileDialog dlg = new SaveFileDialog();
                dlg.DefaultExt = ".txt";
                if (dlg.ShowDialog() ?? false)
                {
                    currentFileName = dlg.FileName;
                }
                else
                {
                    return;
                }
            }
            textEditor.Save(currentFileName);
        }

        void runClick(object sender, EventArgs e)
        {
            RunStatements();
        }

        void textEditor_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5) RunStatements();
        }

        void RunStatements()
        {
            string statementsToRun = "";
            if (textEditor.TextArea.Selection.Length > 0)
                statementsToRun = textEditor.TextArea.Selection.GetText(textEditor.TextArea.Document);
            else
                statementsToRun = textEditor.TextArea.Document.Text;
            console.Pad.Console.RunStatements(statementsToRun);
        }
    }
}
