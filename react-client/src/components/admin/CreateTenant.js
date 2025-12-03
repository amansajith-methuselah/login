import React, { useState } from 'react';
import adminService from '../../services/adminService';

function CreateTenant({ onSuccess, onCancel }) {
  const [formData, setFormData] = useState({
    name: '',
    domain: '',
    logoUrl: '',
    primaryColor: '',
    databaseMode: 'Shared',
    connectionString: '',
  });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);
  const [validationErrors, setValidationErrors] = useState({});

  const handleChange = (e) => {
    const { name, value } = e.target;
    setFormData(prev => ({
      ...prev,
      [name]: value
    }));
    // Clear validation error for this field
    if (validationErrors[name]) {
      setValidationErrors(prev => ({
        ...prev,
        [name]: null
      }));
    }
  };

  const validateForm = () => {
    const errors = {};

    if (!formData.name.trim()) {
      errors.name = 'Tenant name is required';
    }

    if (!formData.domain.trim()) {
      errors.domain = 'Domain is required';
    }

    if (formData.databaseMode === 'Dedicated' && !formData.connectionString.trim()) {
      errors.connectionString = 'Connection string is required for dedicated database mode';
    }

    setValidationErrors(errors);
    return Object.keys(errors).length === 0;
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    
    if (!validateForm()) {
      return;
    }

    try {
      setLoading(true);
      setError(null);

      const payload = {
        name: formData.name,
        domain: formData.domain,
        logoUrl: formData.logoUrl || null,
        primaryColor: formData.primaryColor || null,
        databaseMode: formData.databaseMode,
        connectionString: formData.databaseMode === 'Dedicated' ? formData.connectionString : null
      };

      await adminService.createTenant(payload);
      onSuccess();
    } catch (err) {
      setError(err.response?.data?.error || 'Failed to create tenant');
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div style={styles.container}>
      <h2 style={styles.title}>Create New Tenant</h2>

      {error && (
        <div style={styles.errorBox}>
          {error}
        </div>
      )}

      <form onSubmit={handleSubmit} style={styles.form}>
        <div style={styles.formRow}>
          <div style={styles.formGroup}>
            <label style={styles.label}>
              Tenant Name <span style={styles.required}>*</span>
            </label>
            <input
              type="text"
              name="name"
              value={formData.name}
              onChange={handleChange}
              style={validationErrors.name ? styles.inputError : styles.input}
              placeholder="e.g., Aman Company"
              disabled={loading}
            />
            {validationErrors.name && (
              <div style={styles.validationError}>{validationErrors.name}</div>
            )}
            <small style={styles.hint}>Display name for the tenant</small>
          </div>

          <div style={styles.formGroup}>
            <label style={styles.label}>
              Domain <span style={styles.required}>*</span>
            </label>
            <input
              type="text"
              name="domain"
              value={formData.domain}
              onChange={handleChange}
              style={validationErrors.domain ? styles.inputError : styles.input}
              placeholder="e.g., aman.com or acmecorp.io"
              disabled={loading}
            />
            {validationErrors.domain && (
              <div style={styles.validationError}>{validationErrors.domain}</div>
            )}
            <small style={styles.hint}>Full domain name (TenantId auto-generated)</small>
          </div>
        </div>

        <div style={styles.formRow}>
          <div style={styles.formGroup}>
            <label style={styles.label}>Primary Color</label>
            <div style={styles.colorPickerContainer}>
              <input
                type="color"
                name="primaryColor"
                value={formData.primaryColor || '#667eea'}
                onChange={handleChange}
                style={styles.colorPicker}
                disabled={loading}
              />
              <input
                type="text"
                name="primaryColor"
                value={formData.primaryColor}
                onChange={handleChange}
                style={styles.colorHexInput}
                placeholder="e.g., #1E40AF"
                disabled={loading}
                pattern="^#[0-9A-Fa-f]{6}$"
              />
            </div>
            <small style={styles.hint}>Hex color code for branding (optional)</small>
          </div>

          <div style={styles.formGroup}>
            <label style={styles.label}>Logo URL</label>
            <input
              type="text"
              name="logoUrl"
              value={formData.logoUrl}
              onChange={handleChange}
              style={styles.input}
              placeholder="https://example.com/logo.png"
              disabled={loading}
            />
            <small style={styles.hint}>Logo image URL (optional)</small>
          </div>
        </div>

        <div style={styles.formGroup}>
          <label style={styles.label}>
            Database Mode <span style={styles.required}>*</span>
          </label>
          <select
            name="databaseMode"
            value={formData.databaseMode}
            onChange={handleChange}
            style={styles.select}
            disabled={loading}
          >
            <option value="Shared">Shared Database</option>
            <option value="Dedicated">Dedicated Database</option>
          </select>
          <small style={styles.hint}>
            {formData.databaseMode === 'Shared' 
              ? 'Tenant data stored in shared database with tenant isolation' 
              : 'Tenant gets its own dedicated database'}
          </small>
        </div>

        {formData.databaseMode === 'Dedicated' && (
          <div style={styles.formGroup}>
            <label style={styles.label}>
              Connection String <span style={styles.required}>*</span>
            </label>
            <textarea
              name="connectionString"
              value={formData.connectionString}
              onChange={handleChange}
              style={validationErrors.connectionString ? styles.textareaError : styles.textarea}
              placeholder="Server=localhost;Database=Tenant4Db;Trusted_Connection=True;TrustServerCertificate=True;"
              rows="3"
              disabled={loading}
            />
            {validationErrors.connectionString && (
              <div style={styles.validationError}>{validationErrors.connectionString}</div>
            )}
            <small style={styles.hint}>SQL Server connection string for dedicated database</small>
          </div>
        )}

        <div style={styles.buttonGroup}>
          <button
            type="button"
            onClick={onCancel}
            style={styles.cancelButton}
            disabled={loading}
          >
            Cancel
          </button>
          <button
            type="submit"
            style={styles.submitButton}
            disabled={loading}
          >
            {loading ? 'Creating...' : 'Create Tenant'}
          </button>
        </div>
      </form>
    </div>
  );
}

const styles = {
  container: {
    backgroundColor: 'white',
    borderRadius: '8px',
    boxShadow: '0 2px 4px rgba(0,0,0,0.1)',
    padding: '30px',
    maxWidth: '800px',
    margin: '0 auto',
  },
  title: {
    fontSize: '24px',
    fontWeight: 'bold',
    color: '#333',
    marginBottom: '20px',
  },
  errorBox: {
    backgroundColor: '#f8d7da',
    color: '#721c24',
    padding: '15px',
    borderRadius: '5px',
    marginBottom: '20px',
    border: '1px solid #f5c6cb',
  },
  form: {
    display: 'flex',
    flexDirection: 'column',
    gap: '20px',
  },
  formRow: {
    display: 'grid',
    gridTemplateColumns: '1fr 1fr',
    gap: '20px',
  },
  formGroup: {
    display: 'flex',
    flexDirection: 'column',
    gap: '8px',
  },
  label: {
    fontSize: '14px',
    fontWeight: 'bold',
    color: '#333',
  },
  required: {
    color: '#dc3545',
  },
  input: {
    padding: '10px',
    border: '1px solid #ced4da',
    borderRadius: '4px',
    fontSize: '14px',
  },
  inputError: {
    padding: '10px',
    border: '1px solid #dc3545',
    borderRadius: '4px',
    fontSize: '14px',
    backgroundColor: '#fff5f5',
  },
  select: {
    padding: '10px',
    border: '1px solid #ced4da',
    borderRadius: '4px',
    fontSize: '14px',
  },
  textarea: {
    padding: '10px',
    border: '1px solid #ced4da',
    borderRadius: '4px',
    fontSize: '14px',
    fontFamily: 'monospace',
    resize: 'vertical',
  },
  textareaError: {
    padding: '10px',
    border: '1px solid #dc3545',
    borderRadius: '4px',
    fontSize: '14px',
    fontFamily: 'monospace',
    resize: 'vertical',
    backgroundColor: '#fff5f5',
  },
  hint: {
    fontSize: '12px',
    color: '#6c757d',
  },
  validationError: {
    fontSize: '12px',
    color: '#dc3545',
    marginTop: '-4px',
  },
  buttonGroup: {
    display: 'flex',
    gap: '10px',
    justifyContent: 'flex-end',
    marginTop: '20px',
  },
  cancelButton: {
    padding: '12px 24px',
    backgroundColor: '#6c757d',
    color: 'white',
    border: 'none',
    borderRadius: '5px',
    cursor: 'pointer',
    fontSize: '16px',
  },
  submitButton: {
    padding: '12px 24px',
    backgroundColor: '#28a745',
    color: 'white',
    border: 'none',
    borderRadius: '5px',
    cursor: 'pointer',
    fontSize: '16px',
    fontWeight: 'bold',
  },
  colorPickerContainer: {
    display: 'flex',
    gap: '10px',
    alignItems: 'center',
  },
  colorPicker: {
    width: '60px',
    height: '40px',
    border: '2px solid #ced4da',
    borderRadius: '4px',
    cursor: 'pointer',
    padding: '2px',
  },
  colorHexInput: {
    flex: 1,
    padding: '10px',
    border: '1px solid #ced4da',
    borderRadius: '4px',
    fontSize: '14px',
    fontFamily: 'monospace',
    textTransform: 'uppercase',
  },
};

export default CreateTenant;