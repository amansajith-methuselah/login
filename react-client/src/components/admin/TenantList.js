import React from 'react';

function TenantList({ tenants, onCreateTenant, onViewTenant, onDeleteTenant }) {
  const handleDelete = (tenant) => {
    if (tenant.userCount > 0) {
      alert(`Cannot delete tenant "${tenant.name}" because it has ${tenant.userCount} user(s). Please delete all users first.`);
      return;
    }

    if (tenant.domain.includes('admin')) {
      alert('Cannot delete admin tenant');
      return;
    }

    const confirmMessage = `Are you sure you want to delete tenant "${tenant.name}"?\n\nDomain: ${tenant.domain}\nThis action cannot be undone.`;
    
    if (window.confirm(confirmMessage)) {
      onDeleteTenant(tenant.tenantId, tenant.name);
    }
  };

  return (
    <div style={styles.container}>
      <div style={styles.headerRow}>
        <h2 style={styles.subtitle}>All Tenants ({tenants.length})</h2>
        <button onClick={onCreateTenant} style={styles.createButton}>
          + Create New Tenant
        </button>
      </div>

      <div style={styles.tableContainer}>
        <table style={styles.table}>
          <thead>
            <tr style={styles.headerRow}>
              <th style={styles.th}>Tenant ID</th>
              <th style={styles.th}>Name</th>
              <th style={styles.th}>Domain</th>
              <th style={styles.th}>Database Mode</th>
              <th style={styles.th}>Users</th>
              <th style={styles.th}>Status</th>
              <th style={styles.th}>Actions</th>
            </tr>
          </thead>
          <tbody>
            {tenants.map((tenant) => (
              <tr key={tenant.tenantId} style={styles.row}>
                <td style={styles.td}>{tenant.tenantId}</td>
                <td style={styles.td}>{tenant.name}</td>
                <td style={styles.td}>{tenant.domain}</td>
                <td style={styles.td}>
                  <span style={tenant.databaseMode === 'Dedicated' ? styles.badgeDedicated : styles.badgeShared}>
                    {tenant.databaseMode}
                  </span>
                </td>
                <td style={styles.td}>{tenant.userCount}</td>
                <td style={styles.td}>
                  <span style={tenant.isActive ? styles.badgeActive : styles.badgeInactive}>
                    {tenant.isActive ? 'Active' : 'Inactive'}
                  </span>
                </td>
                <td style={styles.td}>
                  <div style={styles.actionButtons}>
                    <button
                      onClick={() => onViewTenant(tenant)}
                      style={styles.viewButton}
                    >
                      View Details
                    </button>
                    <button
                      onClick={() => handleDelete(tenant)}
                      style={{
                        ...styles.deleteButton,
                        ...(tenant.userCount > 0 || tenant.domain.includes('admin') ? styles.deleteButtonDisabled : {})
                      }}
                      disabled={tenant.userCount > 0 || tenant.domain.includes('admin')}
                      title={
                        tenant.domain.includes('admin') 
                          ? 'Cannot delete admin tenant'
                          : tenant.userCount > 0 
                          ? `Cannot delete tenant with ${tenant.userCount} user(s)`
                          : 'Delete tenant'
                      }
                    >
                      Delete
                    </button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

const styles = {
  container: {
    backgroundColor: 'white',
    borderRadius: '8px',
    boxShadow: '0 2px 4px rgba(0,0,0,0.1)',
    padding: '20px',
  },
  headerRow: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: '20px',
  },
  subtitle: {
    fontSize: '24px',
    fontWeight: 'bold',
    color: '#333',
  },
  createButton: {
    padding: '12px 24px',
    backgroundColor: '#28a745',
    color: 'white',
    border: 'none',
    borderRadius: '5px',
    cursor: 'pointer',
    fontSize: '16px',
    fontWeight: 'bold',
  },
  tableContainer: {
    overflowX: 'auto',
  },
  table: {
    width: '100%',
    borderCollapse: 'collapse',
  },
  th: {
    textAlign: 'left',
    padding: '12px',
    backgroundColor: '#f8f9fa',
    borderBottom: '2px solid #dee2e6',
    fontWeight: 'bold',
    color: '#495057',
  },
  row: {
    borderBottom: '1px solid #dee2e6',
  },
  td: {
    padding: '12px',
  },
  badgeShared: {
    padding: '4px 8px',
    backgroundColor: '#e3f2fd',
    color: '#1976d2',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  badgeDedicated: {
    padding: '4px 8px',
    backgroundColor: '#fff3e0',
    color: '#f57c00',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  badgeActive: {
    padding: '4px 8px',
    backgroundColor: '#d4edda',
    color: '#155724',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  badgeInactive: {
    padding: '4px 8px',
    backgroundColor: '#f8d7da',
    color: '#721c24',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  actionButtons: {
    display: 'flex',
    gap: '8px',
  },
  viewButton: {
    padding: '6px 12px',
    backgroundColor: '#007bff',
    color: 'white',
    border: 'none',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '14px',
  },
  deleteButton: {
    padding: '6px 12px',
    backgroundColor: '#dc3545',
    color: 'white',
    border: 'none',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '14px',
  },
  deleteButtonDisabled: {
    backgroundColor: '#cccccc',
    cursor: 'not-allowed',
    opacity: 0.6,
  },
};

export default TenantList;