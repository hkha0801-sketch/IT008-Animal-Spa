# Receptionist customers flow
- CUSTOMERS opens the selected profile or first active profile. Left cards select other customers.
- Profile remains in upper right; Add Customer, Edit Customer, Add Pet and Edit Pet use the lower right.
- Edit forms use Deactivate instead of Cancel. Confirmation temporarily hides both regions; Cancel restores their visibility and unsaved input; Confirm marks inactive and clears workspace.
- Save updates in-memory demo profiles and customer list. Photos refer to local files. No backend or durable customer storage.
- WPF runtime build and visual testing required on Windows.

## Customer form update
Receptionist ADD/EDIT use the same compact layout: Address below Gmail, Note below Address. Save opens SAVE_CUSTOMER; leaving a changed EDIT offers Save or Discard (no Cancel button; closing the dialog keeps the form). API client sends and reads address; server support is not established by this frontend repository. Existing API create Note restriction remains. Windows build and live API not verified.

### Pet save confirmation
SAVE_PET mirrors SAVE_CUSTOMER: explicit Save opens Cancel/Save; leaving a modified EDIT opens Discard/Save. Unchanged EDIT closes directly. Applies to receptionist demo and API flows.
