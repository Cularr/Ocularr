import { QueryClient } from '@tanstack/react-query';
import Command from 'Commands/Command';
import CommandNames from 'Commands/CommandNames';
import { PLUGINS_PATH } from './usePlugins';

const PLUGIN_COMMANDS: string[] = [
  CommandNames.CheckPluginUpdates,
  CommandNames.InstallPlugin,
  CommandNames.RollbackPlugin,
  CommandNames.UninstallPlugin,
];

export function invalidatePlugins(queryClient: QueryClient) {
  queryClient.invalidateQueries({ queryKey: [PLUGINS_PATH] });
  queryClient.invalidateQueries({ queryKey: [`${PLUGINS_PATH}/schema`] });
  queryClient.invalidateQueries({
    queryKey: [`${PLUGINS_PATH}/action/getVersions`],
  });
  queryClient.invalidateQueries({ queryKey: ['/pluginsource'] });
}

export function invalidatePluginsOnCommand(
  queryClient: QueryClient,
  command: Command
) {
  if (
    PLUGIN_COMMANDS.includes(command.name) &&
    (command.status === 'completed' || command.status === 'failed')
  ) {
    invalidatePlugins(queryClient);
  }
}
