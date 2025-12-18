import axios from 'axios';

const API_BASE_URL = 'https://admin.localhost:5001';  // ← CORRECT

// Configure axios
axios.defaults.withCredentials = true;

const adminService = {
  // Tenant Management
  async getAllTenants() {
    try {
      const response = await axios.get(`${API_BASE_URL}/api/admin/tenants`);
      return response.data;
    } catch (error) {
      console.error('Error fetching tenants:', error);
      throw error;
    }
  },

  async getTenant(tenantId) {
    try {
      const response = await axios.get(`${API_BASE_URL}/api/admin/tenants/${tenantId}`);
      return response.data;
    } catch (error) {
      console.error('Error fetching tenant:', error);
      throw error;
    }
  },

  async createTenant(tenantData) {
    try {
      const response = await axios.post(`${API_BASE_URL}/api/admin/tenants`, tenantData);
      return response.data;
    } catch (error) {
      console.error('Error creating tenant:', error);
      throw error;
    }
  },

  async updateTenant(tenantId, tenantData) {
    try {
      const response = await axios.put(`${API_BASE_URL}/api/admin/tenants/${tenantId}`, tenantData);
      return response.data;
    } catch (error) {
      console.error('Error updating tenant:', error);
      throw error;
    }
  },

  async deleteTenant(tenantId) {
    try {
      const response = await axios.delete(`${API_BASE_URL}/api/admin/tenants/${tenantId}`);
      return response.data;
    } catch (error) {
      console.error('Error deleting tenant:', error);
      throw error;
    }
  },

  // User Management
  async getTenantUsers(tenantId) {
    try {
      const response = await axios.get(`${API_BASE_URL}/api/admin/tenants/${tenantId}/users`);
      return response.data;
    } catch (error) {
      console.error('Error fetching users:', error);
      throw error;
    }
  },

  async deleteUser(tenantId, userId) {
    try {
      const response = await axios.delete(`${API_BASE_URL}/api/admin/tenants/${tenantId}/users/${userId}`);
      return response.data;
    } catch (error) {
      console.error('Error deleting user:', error);
      throw error;
    }
  },

  // ✅ NEW: Role Management
  async getUsersWithRoles() {
    try {
      const response = await axios.get(`${API_BASE_URL}/api/admin/users-with-roles`);
      return response.data;
    } catch (error) {
      console.error('Error fetching users with roles:', error);
      throw error;
    }
  },

  async getTenantRoles(tenantId) {
    try {
      const response = await axios.get(`${API_BASE_URL}/api/admin/tenants/${tenantId}/roles`);
      return response.data;
    } catch (error) {
      console.error('Error fetching tenant roles:', error);
      throw error;
    }
  },

  async assignRole(userId, roleName) {
    try {
      const response = await axios.post(`${API_BASE_URL}/api/admin/users/${userId}/assign-role`, {
        roleName
      });
      return response.data;
    } catch (error) {
      console.error('Error assigning role:', error);
      throw error;
    }
  },

  async createDefaultRoles(tenantId) {
    try {
      const response = await axios.post(`${API_BASE_URL}/api/admin/tenants/${tenantId}/create-default-roles`);
      return response.data;
    } catch (error) {
      console.error('Error creating default roles:', error);
      throw error;
    }
  },

  async createCustomRole(tenantId, roleName) {
  try {
    const response = await axios.post(`${API_BASE_URL}/api/admin/tenants/${tenantId}/roles`, {
      roleName
    });
    return response.data;
  } catch (error) {
    console.error('Error creating custom role:', error);
    throw error;
  }
}
};

export default adminService;