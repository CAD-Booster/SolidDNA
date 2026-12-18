// Get the number of selected objects
var count = 0;
IApplication.ActiveModel?.SelectedObjects(objects => count = objects?.Count ?? 0);

// Let the user know
IApplication.ShowMessageBox($"Looks like you have {count} objects selected");