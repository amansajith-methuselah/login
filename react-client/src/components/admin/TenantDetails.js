import React, { useState, useEffect } from 'react';
import adminService from '../../services/adminService';

function TenantDetails({ tenant, onBack }) {
  const [users, setUsers] = useState([]);
  const [roles, setRoles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [rolesLoading, setRolesLoading] = useState(false);

  useEffect(() => {
    loadData();
  }, [tenant.tenantId]);

  const loadData = async () => {
    await Promise.all([loadUsers(), loadRoles()]);
  };

  const loadUsers = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await adminService.getTenantUsers(tenant.tenantId);
      
      // Get roles for each user
      const usersWithRolesData = await adminService.getUsersWithRoles();
      
      // ✅ Safety check: Ensure both are arrays
      if (!Array.isArray(data)) {
        throw new Error('Invalid user data received');
      }
      
      if (!Array.isArray(usersWithRolesData)) {
        console.warn('Invalid roles data, using empty array');
        setUsers(data.map(user => ({ ...user, roles: [] })));
        return;
      }
      
      // Merge role data with user data
      const enrichedUsers = data.map(user => {
        const userWithRole = usersWithRolesData.find(u => u.id === user.id);
        return {
          ...user,
          roles: userWithRole?.roles || []
        };
      });
      
      setUsers(enrichedUsers);
    } catch (err) {
      setError('Failed to load users');
      console.error('Load users error:', err);
    } finally {
      setLoading(false);
    }
  };

  const loadRoles = async () => {
    try {
      const data = await adminService.getTenantRoles(tenant.tenantId);
      console.log('Roles data received:', data);
      setRoles(Array.isArray(data) ? data : []);
    } catch (err) {
      console.error('Failed to load roles:', err);
      setRoles([]);
    }
  };

  const handleCreateDefaultRoles = async () => {
    if (!window.confirm('Create default roles (Admin, User, Manager) for this tenant?')) {
      return;
    }

    try {
      setRolesLoading(true);
      await adminService.createDefaultRoles(tenant.tenantId);
      alert('Default roles created successfully!');
      await loadRoles();
    } catch (err) {
      alert(`Failed to create roles: ${err.response?.data?.error || err.message}`);
    } finally {
      setRolesLoading(false);
    }
  };

  const handleCreateCustomRole = async () => {
    const roleName = prompt('Enter custom role name:');
    
    if (!roleName) {
      return; // User cancelled
    }

    // Validate role name
    if (roleName.length < 2 || roleName.length > 50) {
      alert('Role name must be between 2 and 50 characters');
      return;
    }

    try {
      setRolesLoading(true);
      await adminService.createCustomRole(tenant.tenantId, roleName);
      alert(`Role "${roleName}" created successfully!`);
      await loadRoles();
    } catch (err) {
      alert(`Failed to create role: ${err.response?.data?.error || err.message}`);
    } finally {
      setRolesLoading(false);
    }
  };

  const handleRoleChange = async (userId, newRole) => {
    try {
      await adminService.assignRole(userId, newRole);
      alert(`Role changed to ${newRole} successfully!`);
      await loadUsers();
    } catch (err) {
      alert(`Failed to change role: ${err.response?.data?.error || err.message}`);
    }
  };

  const handleDeleteUser = async (userId, username) => {
    if (!window.confirm(`Are you sure you want to delete user "${username}"?`)) {
      return;
    }

    try {
      await adminService.deleteUser(tenant.tenantId, userId);
      alert(`User "${username}" deleted successfully`);
      loadUsers();
    } catch (err) {
      alert(`Failed to delete user: ${err.response?.data?.error || err.message}`);
    }
  };

  return (
    <div style={styles.container}>
      {/* Tenant Information */}
      <div style={styles.section}>
        <h2 style={styles.sectionTitle}>Tenant Information</h2>
        <div style={styles.infoGrid}>
          <div style={styles.infoItem}>
            <span style={styles.infoLabel}>Tenant ID:</span>
            <span style={styles.infoValue}>{tenant.tenantId}</span>
          </div>
          <div style={styles.infoItem}>
            <span style={styles.infoLabel}>Name:</span>
            <span style={styles.infoValue}>{tenant.name}</span>
          </div>
          <div style={styles.infoItem}>
            <span style={styles.infoLabel}>Domain:</span>
            <span style={styles.infoValue}>{tenant.domain}</span>
          </div>
          <div style={styles.infoItem}>
            <span style={styles.infoLabel}>Database Mode:</span>
            <span style={tenant.databaseMode === 'Dedicated' ? styles.badgeDedicated : styles.badgeShared}>
              {tenant.databaseMode}
            </span>
          </div>
          <div style={styles.infoItem}>
            <span style={styles.infoLabel}>Status:</span>
            <span style={tenant.isActive ? styles.badgeActive : styles.badgeInactive}>
              {tenant.isActive ? 'Active' : 'Inactive'}
            </span>
          </div>
          <div style={styles.infoItem}>
            <span style={styles.infoLabel}>Created:</span>
            <span style={styles.infoValue}>
              {new Date(tenant.createdAt).toLocaleDateString()}
            </span>
          </div>
          {tenant.primaryColor && (
            <div style={styles.infoItem}>
              <span style={styles.infoLabel}>Primary Color:</span>
              <span style={styles.infoValue}>
                <span style={{...styles.colorBox, backgroundColor: tenant.primaryColor}}></span>
                {tenant.primaryColor}
              </span>
            </div>
          )}
        </div>
      </div>

      {/* Roles Section */}
      <div style={styles.section}>
        <div style={styles.sectionHeader}>
          <h2 style={styles.sectionTitle}>Roles ({roles.length})</h2>
          <div style={styles.buttonGroup}>
            <button 
              onClick={handleCreateDefaultRoles} 
              style={styles.createRolesButton}
              disabled={rolesLoading}
            >
              {rolesLoading ? 'Creating...' : '+ Create Default Roles'}
            </button>
            <button 
              onClick={handleCreateCustomRole} 
              style={styles.createCustomRoleButton}
              disabled={rolesLoading}
            >
              + Create Custom Role
            </button>
          </div>
        </div>

        {roles.length === 0 ? (
          <div style={styles.emptyState}>
            No roles found. Click "Create Default Roles" to add Admin, User, and Manager roles.
          </div>
        ) : (
          <div style={styles.rolesGrid}>
            {roles.map((role) => (
              <div key={role.id} style={styles.roleCard}>
                <div style={styles.roleName}>{role.name}</div>
                <div style={styles.roleCount}>{role.userCount} users</div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Users Section */}
      <div style={styles.section}>
        <div style={styles.sectionHeader}>
          <h2 style={styles.sectionTitle}>Users ({users.length})</h2>
        </div>

        {loading && <div style={styles.loading}>Loading users...</div>}
        {error && <div style={styles.error}>{error}</div>}

        {!loading && !error && users.length === 0 && (
          <div style={styles.emptyState}>
            No users found for this tenant
          </div>
        )}

        {!loading && !error && users.length > 0 && (
          <div style={styles.tableContainer}>
            <table style={styles.table}>
              <thead>
                <tr>
                  <th style={styles.th}>Username</th>
                  <th style={styles.th}>Email</th>
                  <th style={styles.th}>Phone</th>
                  <th style={styles.th}>Role</th>
                  <th style={styles.th}>Email Verified</th>
                  <th style={styles.th}>Status</th>
                  <th style={styles.th}>Actions</th>
                </tr>
              </thead>
              <tbody>
                {users.map((user) => (
                  <tr key={user.id} style={styles.row}>
                    <td style={styles.td}>{user.userName}</td>
                    <td style={styles.td}>{user.email}</td>
                    <td style={styles.td}>{user.phoneNumber || '-'}</td>
                    <td style={styles.td}>
                      {roles.length > 0 ? (
                        <select
                          value={user.roles[0] || ''}
                          onChange={(e) => handleRoleChange(user.id, e.target.value)}
                          style={styles.roleSelect}
                        >
                          <option value="">No Role</option>
                          {roles.map((role) => (
                            <option key={role.id} value={role.name}>
                              {role.name}
                            </option>
                          ))}
                        </select>
                      ) : (
                        <span style={styles.noRoleText}>
                          {user.roles[0] || 'No Role'}
                        </span>
                      )}
                    </td>
                    <td style={styles.td}>
                      <span style={user.emailConfirmed ? styles.badgeYes : styles.badgeNo}>
                        {user.emailConfirmed ? 'Yes' : 'No'}
                      </span>
                    </td>
                    <td style={styles.td}>
                      {user.isLockedOut ? (
                        <span style={styles.badgeLocked}>Locked</span>
                      ) : (
                        <span style={styles.badgeActive}>Active</span>
                      )}
                    </td>
                    <td style={styles.td}>
                      <button
                        onClick={() => handleDeleteUser(user.id, user.userName)}
                        style={styles.deleteButton}
                      >
                        Delete
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

const styles = {
  container: {
    display: 'flex',
    flexDirection: 'column',
    gap: '30px',
  },
  section: {
    backgroundColor: 'white',
    borderRadius: '8px',
    boxShadow: '0 2px 4px rgba(0,0,0,0.1)',
    padding: '20px',
  },
  sectionHeader: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: '20px',
  },
  sectionTitle: {
    fontSize: '20px',
    fontWeight: 'bold',
    color: '#333',
    margin: 0,
  },
  buttonGroup: {
    display: 'flex',
    gap: '10px',
  },
  createRolesButton: {
    padding: '10px 20px',
    backgroundColor: '#28a745',
    color: 'white',
    border: 'none',
    borderRadius: '5px',
    cursor: 'pointer',
    fontSize: '14px',
    fontWeight: 'bold',
  },
  createCustomRoleButton: {
    padding: '10px 20px',
    backgroundColor: '#007bff',
    color: 'white',
    border: 'none',
    borderRadius: '5px',
    cursor: 'pointer',
    fontSize: '14px',
    fontWeight: 'bold',
  },
  infoGrid: {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fit, minmax(250px, 1fr))',
    gap: '15px',
  },
  infoItem: {
    display: 'flex',
    flexDirection: 'column',
    gap: '5px',
  },
  infoLabel: {
    fontSize: '12px',
    color: '#6c757d',
    fontWeight: 'bold',
    textTransform: 'uppercase',
  },
  infoValue: {
    fontSize: '16px',
    color: '#333',
    display: 'flex',
    alignItems: 'center',
    gap: '8px',
  },
  colorBox: {
    width: '20px',
    height: '20px',
    borderRadius: '4px',
    border: '1px solid #dee2e6',
  },
  rolesGrid: {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fill, minmax(150px, 1fr))',
    gap: '15px',
  },
  roleCard: {
    padding: '15px',
    backgroundColor: '#f8f9fa',
    borderRadius: '8px',
    border: '2px solid #dee2e6',
    textAlign: 'center',
  },
  roleName: {
    fontSize: '16px',
    fontWeight: 'bold',
    color: '#333',
    marginBottom: '5px',
  },
  roleCount: {
    fontSize: '14px',
    color: '#6c757d',
  },
  loading: {
    textAlign: 'center',
    padding: '40px',
    color: '#6c757d',
  },
  error: {
    backgroundColor: '#f8d7da',
    color: '#721c24',
    padding: '15px',
    borderRadius: '5px',
  },
  emptyState: {
    textAlign: 'center',
    padding: '40px',
    color: '#6c757d',
    fontSize: '16px',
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
  roleSelect: {
    padding: '6px 10px',
    borderRadius: '4px',
    border: '1px solid #ced4da',
    fontSize: '14px',
    cursor: 'pointer',
  },
  noRoleText: {
    color: '#6c757d',
    fontStyle: 'italic',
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
  badgeLocked: {
    padding: '4px 8px',
    backgroundColor: '#f8d7da',
    color: '#721c24',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  badgeYes: {
    padding: '4px 8px',
    backgroundColor: '#d4edda',
    color: '#155724',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  badgeNo: {
    padding: '4px 8px',
    backgroundColor: '#fff3cd',
    color: '#856404',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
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
};

export default TenantDetails;