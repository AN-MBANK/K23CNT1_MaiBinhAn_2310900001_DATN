// @ts-nocheck

(() => {
          // ================================
          // LOAD DEPARTMENT DATA
          // ================================

          const departmentTableBody = document.getElementById(
              'hrOrgDepartmentTableBody'
          );

          const totalDepartmentsElement = document.getElementById(
              'hrOrgTotalDepartments'
          );

          const totalEmployeesElement = document.getElementById(
              'hrOrgTotalDepartmentEmployees'
          );

          async function loadDepartments() {
              try {
                  const response = await fetch('/MBA_HR/DepartmentsData', {
                      method: 'GET',
                      headers: {
                          'Accept': 'application/json'
                      }
                  });

                  if (!response.ok) {
                      throw new Error('Không thể tải dữ liệu phòng ban.');
                  }

                  const result = await response.json();

                  if (!result.success) {
                      throw new Error('API trả về dữ liệu không hợp lệ.');
                  }

                  renderDepartments(result.data);
                  renderDepartmentStatistics(result.statistics);

              } catch (error) {
                  console.error('Department error:', error);

                  departmentTableBody.innerHTML = `
                      <tr>
                          <td colspan="6">
                              <div class="hr-org-empty">
                                  <i class="bi bi-exclamation-circle"></i>
                                  <strong>Không thể tải dữ liệu phòng ban</strong>
                                  <span>Vui lòng tải lại trang.</span>
                              </div>
                          </td>
                      </tr>
                  `;
              }
          }
                  // ================================
        // LOAD POSITION DATA
        // ================================

        const positionTableBody = document.getElementById(
            'hrOrgPositionTableBody'
        );

        const totalPositionsElement = document.getElementById(
            'hrOrgTotalPositions'
        );

        async function loadPositions() {
            try {
                const response = await fetch('/MBA_HR/PositionsData', {
                    method: 'GET',
                    headers: {
                        'Accept': 'application/json'
                    }
                });

                if (!response.ok) {
                    throw new Error('Không thể tải dữ liệu chức vụ.');
                }

                const result = await response.json();

                if (!result.success) {
                    throw new Error('API trả về dữ liệu chức vụ không hợp lệ.');
                }

                renderPositions(result.data);
                renderPositionStatistics(result.statistics);

            } catch (error) {
                console.error('Position error:', error);

                positionTableBody.innerHTML = `
                    <tr>
                        <td colspan="6">
                            <div class="hr-org-empty">
                                <i class="bi bi-exclamation-circle"></i>
                                <strong>Không thể tải dữ liệu chức vụ</strong>
                                <span>Vui lòng tải lại trang.</span>
                            </div>
                        </td>
                    </tr>
                `;
            }
        }

        function renderPositions(positions) {
            if (!positions || positions.length === 0) {
                positionTableBody.innerHTML = `
                    <tr>
                        <td colspan="6">
                            <div class="hr-org-empty">
                                <i class="bi bi-person-badge"></i>
                                <strong>Chưa có dữ liệu chức vụ</strong>
                                <span>Chưa có chức vụ nào được khai báo.</span>
                            </div>
                        </td>
                    </tr>
                `;
                return;
            }

            positionTableBody.innerHTML = positions.map(position => `
                <tr>
                    <td>${escapeHtml(position.code)}</td>
                    <td>${escapeHtml(position.name)}</td>
                    <td>${position.employeeCount}</td>
                    <td>${escapeHtml(position.description || '—')}</td>
                    <td>
                        ${position.status === 'active'
                            ? 'Đang hoạt động'
                            : 'Ngừng hoạt động'}
                    </td>
                       <td>
                         <div class="hr-org-actions">
                                <button type="button"
                                        class="hr-org-edit-position"
                                        data-id="${position.id}">
                                    <i class="bi bi-pencil-square"></i>
                                    Sửa
                                </button>

                                <button type="button"
                                        class="hr-org-delete-position"
                                        data-id="${position.id}">
                                    <i class="bi bi-trash"></i>
                                    Xóa
                                </button>
                            </div>
                    </td>
                </tr>
            `).join('');
        }
                        // POSITION TABLE ACTIONS
        positionTableBody.addEventListener('click', async function (event) {

            // EDIT POSITION
            const editButton = event.target.closest('.hr-org-edit-position');

            if (editButton) {
                const positionId = editButton.dataset.id;

                try {
                    const response = await fetch('/MBA_HR/PositionsData', {
                        method: 'GET',
                        headers: {
                            'Accept': 'application/json'
                        }
                    });

                    if (!response.ok) {
                        throw new Error('Không thể tải dữ liệu chức vụ.');
                    }

                    const result = await response.json();

                    if (!result.success) {
                        throw new Error('Dữ liệu chức vụ không hợp lệ.');
                    }

                    const position = result.data.find(
                        item => String(item.id) === String(positionId)
                    );

                    if (!position) {
                        throw new Error('Không tìm thấy chức vụ cần chỉnh sửa.');
                    }

                    editPositionId.value = position.id;
                    editPositionCode.value = position.code;
                    editPositionName.value = position.name;
                    editPositionDescription.value = position.description || '';
                    editPositionStatus.value = position.status;

                    openModal(editPositionModal, 'hrOrgEditPositionCode');

                } catch (error) {
                    console.error('Edit position error:', error);
                    alert(error.message);
                }

                return;
            }

            // DELETE POSITION
            const deleteButton = event.target.closest('.hr-org-delete-position');

            if (deleteButton) {
                const positionId = deleteButton.dataset.id;
                await deletePosition(positionId);
            }
        });
        function renderPositionStatistics(statistics) {
            totalPositionsElement.textContent = statistics.total;
        }
          function renderDepartments(departments) {
              if (!departments || departments.length === 0) {
                  departmentTableBody.innerHTML = `
                      <tr>
                          <td colspan="6">
                              <div class="hr-org-empty">
                                  <i class="bi bi-building"></i>
                                  <strong>Chưa có dữ liệu phòng ban</strong>
                                  <span>Chưa có phòng ban nào được khai báo.</span>
                              </div>
                          </td>
                      </tr>
                  `;
                  return;
              }

              departmentTableBody.innerHTML = departments.map(department => `
                  <tr>
                      <td>${escapeHtml(department.code)}</td>
                      <td>${escapeHtml(department.name)}</td>
                      <td>${escapeHtml(department.manager)}</td>
                      <td>${department.employeeCount}</td>
                      <td>
                          ${department.status === 'active'
                              ? 'Đang hoạt động'
                              : 'Ngừng hoạt động'}
                      </td>
                             <td>
                     <div class="hr-org-actions">
              <button type="button"
                      class="hr-org-edit-department"
                      data-id="${department.id}">
                  <i class="bi bi-pencil-square"></i>
                  Sửa
              </button>

              <button type="button"
                      class="hr-org-delete-department"
                      data-id="${department.id}">
                  <i class="bi bi-trash"></i>
                  Xóa
              </button>
          </div>
          </td>
                  </tr>
              `).join('');
          }

          function renderDepartmentStatistics(statistics) {
              totalDepartmentsElement.textContent = statistics.total;
              totalEmployeesElement.textContent = statistics.totalEmployees;
          }

          function escapeHtml(value) {
              return String(value ?? '').replace(/[&<>"']/g, character => ({
                  '&': '&amp;',
                  '<': '&lt;',
                  '>': '&gt;',
                  '"': '&quot;',
                  "'": '&#39;'
              })[character]);
          }
                      const departmentModal = document.getElementById('hrOrgDepartmentModal');
                      const positionModal = document.getElementById('hrOrgPositionModal');
                              // EDIT POSITION
        const editPositionModal = document.getElementById('hrOrgEditPositionModal');

        const editPositionId = document.getElementById('hrOrgEditPositionId');
        const editPositionCode = document.getElementById('hrOrgEditPositionCode');
        const editPositionName = document.getElementById('hrOrgEditPositionName');
        const editPositionDescription = document.getElementById('hrOrgEditPositionDescription');
        const editPositionStatus = document.getElementById('hrOrgEditPositionStatus');

        const updatePositionButton = document.getElementById('hrOrgUpdatePosition');
                      const openDepartment = document.getElementById('hrOrgOpenDepartment');
                      const openPosition = document.getElementById('hrOrgOpenPosition');
                              // EDIT DEPARTMENT
          const editDepartmentModal = document.getElementById(
              'hrOrgEditDepartmentModal'
          );

          const editDepartmentId = document.getElementById(
              'hrOrgEditDepartmentId'
          );

          const editDepartmentCode = document.getElementById(
              'hrOrgEditDepartmentCode'
          );

          const editDepartmentName = document.getElementById(
              'hrOrgEditDepartmentName'
          );

          const editDepartmentManager = document.getElementById(
              'hrOrgEditDepartmentManager'
          );

          const editDepartmentDescription = document.getElementById(
              'hrOrgEditDepartmentDescription'
          );

          const editDepartmentStatus = document.getElementById(
              'hrOrgEditDepartmentStatus'
          );
                  const updateDepartmentButton = document.getElementById(
              'hrOrgUpdateDepartment'
          );
                  async function loadEditDepartmentManagers(departmentId) {
              editDepartmentManager.innerHTML = `
                  <option value="">-- Chưa bổ nhiệm trưởng phòng --</option>
              `;

              const response = await fetch(
                  `/MBA_HR/DepartmentManagers?departmentId=${departmentId}`,
                  {
                      method: 'GET',
                      headers: {
                          'Accept': 'application/json'
                      }
                  }
              );

              if (!response.ok) {
                  throw new Error('Không thể tải danh sách trưởng phòng.');
              }

              const result = await response.json();

              if (!result.success) {
                  throw new Error(result.message || 'Dữ liệu không hợp lệ.');
              }

              result.data.forEach(employee => {
                  const option = document.createElement('option');

                  option.value = employee.id;
                  option.textContent = `${employee.code} - ${employee.name}`;

                  editDepartmentManager.appendChild(option);
              });

          }
                  async function openEditDepartment(id) {
              try {
                  // Lấy dữ liệu phòng ban
                  const response = await fetch('/MBA_HR/DepartmentsData', {
                      method: 'GET',
                      headers: {
                          'Accept': 'application/json'
                      }
                  });

                  if (!response.ok) {
                      throw new Error('Không thể tải dữ liệu phòng ban.');
                  }

                  const result = await response.json();

                  if (!result.success) {
                      throw new Error(result.message || 'Dữ liệu không hợp lệ.');
                  }

                  // Tìm phòng ban cần chỉnh sửa
                  const department = result.data.find(
                      item => Number(item.id) === Number(id)
                  );

                  if (!department) {
                      throw new Error('Không tìm thấy phòng ban cần chỉnh sửa.');
                  }

                  // Điền thông tin vào form
                  editDepartmentId.value = department.id;
                  editDepartmentCode.value = department.code;
                  editDepartmentName.value = department.name;
                  editDepartmentDescription.value = department.description || '';
                  editDepartmentStatus.value = department.status;

                  // Tải nhân viên thuộc phòng ban
                  await loadEditDepartmentManagers(department.id);

                  // Chọn trưởng phòng hiện tại
                  if (department.managerEmployeeId) {
                      editDepartmentManager.value =
                          String(department.managerEmployeeId);
                  } else {
                      editDepartmentManager.value = '';
                  }

                  // Mở modal
                  openModal(editDepartmentModal, 'hrOrgEditDepartmentCode');

              } catch (error) {
                  console.error('Open edit department error:', error);
                  alert(error.message);
              }
                  }
        async function updateDepartment() {
              const departmentId = Number(editDepartmentId.value);
              const departmentCode = editDepartmentCode.value.trim();
              const departmentName = editDepartmentName.value.trim();
              const description = editDepartmentDescription.value.trim();
              const managerValue = editDepartmentManager.value;
              const status = editDepartmentStatus.value;

              // Kiểm tra dữ liệu bắt buộc
              if (!departmentCode || !departmentName) {
                  alert('Vui lòng nhập mã phòng ban và tên phòng ban.');
                  return;
              }

              if (!departmentId) {
                  alert('Không xác định được phòng ban cần cập nhật.');
                  return;
              }

              const tokenElement = document.querySelector(
                  'input[name="__RequestVerificationToken"]'
              );

              if (!tokenElement) {
                  alert('Không tìm thấy mã xác thực bảo mật.');
                  return;
              }

              const requestData = {
                  departmentId: departmentId,
                  departmentCode: departmentCode,
                  departmentName: departmentName,
                  description: description || null,
                  managerEmployeeId: managerValue ? Number(managerValue) : null,
                  isActive: status === 'active'
              };

              try {
                  updateDepartmentButton.disabled = true;

                  const response = await fetch('/MBA_HR/UpdateDepartment', {
                      method: 'POST',
                      headers: {
                          'Content-Type': 'application/json',
                          'Accept': 'application/json',
                          'RequestVerificationToken': tokenElement.value
                      },
                      body: JSON.stringify(requestData)
                  });

                  const result = await response.json();

                  if (!response.ok || !result.success) {
                      const errorMessage = result.errors?.join('\n')
                          || result.message
                          || 'Không thể cập nhật phòng ban.';

                      throw new Error(errorMessage);
                  }

                  alert(result.message || 'Cập nhật phòng ban thành công!');

                  closeModal(editDepartmentModal);

                  // Tải lại danh sách phòng ban
                  await loadDepartments();

              } catch (error) {
                  console.error('Update department error:', error);
                  alert(error.message);

              } finally {
                  updateDepartmentButton.disabled = false;
              }
          }
                  async function deleteDepartment(id) {
              const confirmed = confirm(
                  'Bạn có chắc chắn muốn xóa phòng ban này không?'
              );

              if (!confirmed) return;

              const tokenElement = document.querySelector(
                  'input[name="__RequestVerificationToken"]'
              );

              if (!tokenElement) {
                  alert('Không tìm thấy mã xác thực bảo mật.');
                  return;
              }

              try {
                  const response = await fetch(
                      `/MBA_HR/DeleteDepartment?id=${id}`,
                      {
                          method: 'POST',
                          headers: {
                              'Accept': 'application/json',
                              'RequestVerificationToken': tokenElement.value
                          }
                      }
                  );

                  const result = await response.json();

                  if (!response.ok || !result.success) {
                      throw new Error(
                          result.message || 'Không thể xóa phòng ban.'
                      );
                  }

                  alert(result.message || 'Xóa phòng ban thành công!');

                  await loadDepartments();

              } catch (error) {
                  console.error('Delete department error:', error);
                  alert(error.message);
              }
          }
                      const saveDepartmentButton = document.getElementById('hrOrgSaveDepartment');

          async function saveDepartment() {
              const departmentCode = document.getElementById('hrOrgDepartmentCode').value.trim();
              const departmentName = document.getElementById('hrOrgDepartmentName').value.trim();
              const description = document.getElementById('hrOrgDepartmentDescription').value.trim();
              const managerValue = departmentManagerSelect.value;
              const status = document.getElementById('hrOrgDepartmentStatus').value;

              // Kiểm tra dữ liệu bắt buộc
              if (!departmentCode || !departmentName) {
                  alert('Vui lòng nhập mã phòng ban và tên phòng ban.');
                  return;
              }

              const token = document.querySelector(
                  'input[name="__RequestVerificationToken"]'
              ).value;

              const requestData = {
                  departmentCode: departmentCode,
                  departmentName: departmentName,
                  description: description || null,
                  managerEmployeeId: managerValue ? Number(managerValue) : null,
                  isActive: status === 'active'
              };

              try {
                  saveDepartmentButton.disabled = true;

                  const response = await fetch('/MBA_HR/CreateDepartment', {
                      method: 'POST',
                      headers: {
                          'Content-Type': 'application/json',
                          'Accept': 'application/json',
                          'RequestVerificationToken': token
                      },
                      body: JSON.stringify(requestData)
                  });

                  const result = await response.json();

                  if (!response.ok || !result.success) {
                      const errorMessage = result.errors?.join('\n')
                          || result.message
                          || 'Không thể tạo phòng ban.';

                      throw new Error(errorMessage);
                  }

                  alert(result.message || 'Thêm phòng ban thành công!');

                  // Đóng modal
                  closeModal(departmentModal);

                  // Xóa dữ liệu cũ trong form
                  document.getElementById('hrOrgDepartmentCode').value = '';
                  document.getElementById('hrOrgDepartmentName').value = '';
                  document.getElementById('hrOrgDepartmentDescription').value = '';
                  departmentManagerSelect.value = '';
                  document.getElementById('hrOrgDepartmentStatus').value = 'active';

                  // Tải lại danh sách phòng ban
                  await loadDepartments();

              } catch (error) {
                  console.error('Create department error:', error);
                  alert(error.message);
              } finally {
                  saveDepartmentButton.disabled = false;
              }
          }
                      // ================================
                      // LOAD EMPLOYEES FOR DEPARTMENT MANAGER
                      // ================================

                      const departmentManagerSelect = document.getElementById(
                          'hrOrgDepartmentManager'
                      );

                               
                      async function loadDepartmentManagers() {
                          try {
                              const response = await fetch('/MBA_HR/EmployeesData?status=active', {
                                  method: 'GET',
                                  headers: {
                                      'Accept': 'application/json'
                                  }
                              });

                              if (!response.ok) {
                                  throw new Error('Không thể tải danh sách nhân viên.');
                              }

                              const result = await response.json();

                              if (!result.success) {
                                  throw new Error('Dữ liệu nhân viên không hợp lệ.');
                              }

                              const employees = result.data || [];

                              departmentManagerSelect.innerHTML = `
                                  <option value="">-- Chưa bổ nhiệm trưởng phòng --</option>
                              `;

                              employees.forEach(employee => {
                                  const option = document.createElement('option');

                                  option.value = employee.id;
                                  option.textContent = `${employee.code} - ${employee.name}`;

                                  departmentManagerSelect.appendChild(option);
                              });

                          } catch (error) {
                              console.error('Department manager error:', error);

                              departmentManagerSelect.innerHTML = `
                                  <option value="">Không thể tải danh sách nhân viên</option>
                              `;
                          }

                      }
                        loadDepartments();
                        loadDepartmentManagers();
                        loadPositions();

                      function openModal(modal, focusId) {
                          modal.classList.add('is-open');
                          modal.setAttribute('aria-hidden', 'false');
                          document.body.classList.add('hr-org-modal-open');
                          const focusTarget = document.getElementById(focusId);
                          if (focusTarget) window.setTimeout(() => focusTarget.focus(), 40);
                      }

                      function closeModal(modal) {
                          modal.classList.remove('is-open');
                          modal.setAttribute('aria-hidden', 'true');
                          if (!document.querySelector('.hr-org-modal-backdrop.is-open')) {
                              document.body.classList.remove('hr-org-modal-open');
                          }
                      }
                      saveDepartmentButton?.addEventListener('click', saveDepartment);

        // ================================
        // CREATE POSITION
        // ================================

        const savePositionButton = document.getElementById(
            'hrOrgSavePosition'
        );

        const positionCodeInput = document.getElementById(
            'hrOrgPositionCode'
        );

        const positionNameInput = document.getElementById(
            'hrOrgPositionName'
        );

        const positionDescriptionInput = document.getElementById(
            'hrOrgPositionDescription'
        );

        const positionStatusSelect = document.getElementById(
            'hrOrgPositionStatus'
        );

        async function savePosition() {
            const positionCode = positionCodeInput.value.trim().toUpperCase();
            const positionName = positionNameInput.value.trim();
            const description = positionDescriptionInput.value.trim();
            const isActive = positionStatusSelect.value === 'active';

            if (!positionCode || !positionName) {
                alert('Vui lòng nhập mã chức vụ và tên chức vụ.');
                return;
            }

            const tokenElement = document.querySelector(
                'input[name="__RequestVerificationToken"]'
            );

            if (!tokenElement) {
                alert('Không tìm thấy mã xác thực bảo mật.');
                return;
            }

            const requestData = {
                positionCode: positionCode,
                positionName: positionName,
                description: description || null,
                isActive: isActive
            };

            try {
                savePositionButton.disabled = true;

                const response = await fetch('/MBA_HR/CreatePosition', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'Accept': 'application/json',
                        'RequestVerificationToken': tokenElement.value
                    },
                    body: JSON.stringify(requestData)
                });

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || 'Không thể thêm chức vụ.'
                    );
                }

                alert(result.message || 'Thêm chức vụ thành công!');

                closeModal(positionModal);

                positionCodeInput.value = '';
                positionNameInput.value = '';
                positionDescriptionInput.value = '';
                positionStatusSelect.value = 'active';

                // Tải lại danh sách chức vụ từ server
                window.location.reload();

            } catch (error) {
                console.error('Create position error:', error);
                alert(error.message);
            } finally {
                savePositionButton.disabled = false;
            }
        }

        savePositionButton?.addEventListener('click', savePosition);
                // UPDATE POSITION
        async function updatePosition() {
            const positionId = Number(editPositionId.value);
            const positionCode = editPositionCode.value.trim().toUpperCase();
            const positionName = editPositionName.value.trim();
            const description = editPositionDescription.value.trim();
            const isActive = editPositionStatus.value === 'active';

            if (!positionId) {
                alert('Không xác định được chức vụ cần cập nhật.');
                return;
            }

            if (!positionCode || !positionName) {
                alert('Vui lòng nhập mã chức vụ và tên chức vụ.');
                return;
            }

            const tokenElement = document.querySelector(
                'input[name="__RequestVerificationToken"]'
            );

            if (!tokenElement) {
                alert('Không tìm thấy mã xác thực bảo mật.');
                return;
            }

            const requestData = {
                positionId: positionId,
                positionCode: positionCode,
                positionName: positionName,
                description: description || null,
                isActive: isActive
            };

            try {
                updatePositionButton.disabled = true;

                const response = await fetch('/MBA_HR/UpdatePosition', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'Accept': 'application/json',
                        'RequestVerificationToken': tokenElement.value
                    },
                    body: JSON.stringify(requestData)
                });

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || 'Không thể cập nhật chức vụ.'
                    );
                }

                alert(result.message || 'Cập nhật chức vụ thành công!');

                closeModal(editPositionModal);

                window.location.reload();

            } catch (error) {
                console.error('Update position error:', error);
                alert(error.message);
            } finally {
                updatePositionButton.disabled = false;
            }
        }

        updatePositionButton?.addEventListener('click', updatePosition);
                // DELETE POSITION
        async function deletePosition(positionId) {
            const confirmed = confirm(
                'Bro có chắc chắn muốn xóa chức vụ này không?'
            );

            if (!confirmed) return;

            const tokenElement = document.querySelector(
                'input[name="__RequestVerificationToken"]'
            );

            if (!tokenElement) {
                alert('Không tìm thấy mã xác thực bảo mật.');
                return;
            }

            try {
                const response = await fetch(
                    `/MBA_HR/DeletePosition?id=${positionId}`,
                    {
                        method: 'POST',
                        headers: {
                            'Accept': 'application/json',
                            'RequestVerificationToken': tokenElement.value
                        }
                    }
                );

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || 'Không thể xóa chức vụ.'
                    );
                }

                alert(result.message || 'Xóa chức vụ thành công!');

                await loadPositions();

            } catch (error) {
                console.error('Delete position error:', error);
                alert(error.message);
            }
        }

                              // EDIT DEPARTMENT BUTTON
             updateDepartmentButton?.addEventListener('click',updateDepartment );
                  departmentTableBody.addEventListener('click', event => {

            // Nút Sửa
            const editButton = event.target.closest(
                '.hr-org-edit-department'
            );

            if (editButton) {
                const departmentId = editButton.dataset.id;
                openEditDepartment(departmentId);
                return;
            }

            // Nút Xóa
            const deleteButton = event.target.closest(
                '.hr-org-delete-department'
            );

            if (deleteButton) {
                const departmentId = deleteButton.dataset.id;
                deleteDepartment(departmentId);
            }
        });
                      openDepartment?.addEventListener('click', () => openModal(departmentModal, 'hrOrgDepartmentCode'));
                      openPosition?.addEventListener('click', () => openModal(positionModal, 'hrOrgPositionCode'));

                      document.querySelectorAll('[data-org-close="department"]').forEach(button => {
                          button.addEventListener('click', () => closeModal(departmentModal));
                      });
                      document.querySelectorAll('[data-org-close="position"]').forEach(button => {
                          button.addEventListener('click', () => closeModal(positionModal));
                      });
                      document.querySelectorAll('[data-org-close="edit-department"]').forEach(button => {
                          button.addEventListener('click', () => closeModal(editDepartmentModal));
                      });
                      document.querySelectorAll('[data-org-close="edit-position"]').forEach(button => {
                        button.addEventListener('click', () => closeModal(editPositionModal));
                    });
                    [departmentModal, editDepartmentModal, positionModal, editPositionModal].forEach(modal => {
                          modal.addEventListener('click', event => {
                              if (event.target === modal) closeModal(modal);
                          });
                      });

                      document.addEventListener('keydown', event => {
                          if (event.key === 'Escape') {
                     [departmentModal, editDepartmentModal, positionModal, editPositionModal].forEach(modal => {                                  if (modal.classList.contains('is-open')) closeModal(modal);
                              });
                          }
                      });
                  })();
