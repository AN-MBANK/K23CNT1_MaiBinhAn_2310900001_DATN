// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {
            const search = document.getElementById("helpSearch");
            const groups = document.querySelectorAll(".help-faq-group");
            const noResult = document.getElementById("helpNoResult");

            search.addEventListener("input", function () {
                const keyword = this.value.trim().toLocaleLowerCase("vi");
                let hasResults = 0;
                
                groups.forEach(group => {
                    let groupHasResults = 0;
                    const items = group.querySelectorAll(".help-faq-item");
                    
                    items.forEach(item => {
                        const matched = item.textContent.toLocaleLowerCase("vi").includes(keyword);
                        item.hidden = !matched;
                        if (matched) {
                            groupVisible++;
                            totalVisible++;
                        }
                    });

                    group.hidden = groupVisible === 0;
                });

                noResult.hidden = totalVisible === 0;
            });
        });
