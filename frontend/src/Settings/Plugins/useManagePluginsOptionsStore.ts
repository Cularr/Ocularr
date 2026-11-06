import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import { SortDirection } from 'Helpers/Props/sortDirections';
import { PluginModel } from 'Settings/Plugins/usePlugins';

export interface ManagePluginsOptions {
  sortKey: keyof PluginModel;
  sortDirection: SortDirection;
}

const { useOptions, setSort } = createOptionsStore<ManagePluginsOptions>(
  'manage_plugins_options',
  () => {
    return {
      sortKey: 'name',
      sortDirection: 'ascending',
    };
  }
);

export const useManagePluginsOptions = useOptions;
export const setManagePluginsSort = setSort;
