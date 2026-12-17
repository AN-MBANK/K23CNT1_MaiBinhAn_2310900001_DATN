// @ts-nocheck

(() => {
            const avatarInput = document.getElementById('profileAvatarInput');
            const preview = document.getElementById('profilePhotoPreview');

            if (!(avatarInput instanceof HTMLInputElement) || !preview) return;

            avatarInput.addEventListener('change', () => {
                const file = avatarInput.files?.[0];
                if (!file) return;
                if (!file.type.startsWith('image/')) return;

                const reader = new FileReader();
                reader.onload = () => {
                    if (typeof reader.result !== 'string') return;

                    preview.style.backgroundImage = `url("${reader.result}")`;
                    preview.classList.add('has-image');
                    preview.textContent = '';
                };
                reader.readAsDataURL(file);
            });
        })();
