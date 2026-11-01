import {
  HubConnection,
  HubConnectionBuilder,
  LogLevel,
} from '@microsoft/signalr';
import { QueryKey, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef } from 'react';
import { throttledRefreshQueue } from 'Activity/Queue/queueRefresh';
import { setAppValue, setVersion } from 'App/appStore';
import ModelBase from 'App/ModelBase';
import Command from 'Commands/Command';
import { useUpdateCommand } from 'Commands/useCommands';
import { PagedQueryResponse } from 'Helpers/Hooks/usePagedApiQuery';
import Series from 'Series/Series';
import { DownloadClientModel } from 'Settings/DownloadClients/DownloadClients/useDownloadClients';
import { ImportListModel } from 'Settings/ImportLists/ImportLists/useImportLists';
import { IndexerModel } from 'Settings/Indexers/useIndexers';
import { MetadataModel } from 'Settings/Metadata/useMetadata';
import { NotificationModel } from 'Settings/Notifications/useConnections';
import {
  invalidatePlugins,
  invalidatePluginsOnCommand,
} from 'Settings/Plugins/invalidatePlugins';
import { repopulatePage } from 'Utilities/pagePopulator';
import SignalRLogger from 'Utilities/SignalRLogger';
import Work from 'Work/Work';
import { WorkFile } from 'WorkFile/WorkFile';

type SignalRAction = 'sync' | 'created' | 'updated' | 'deleted';

interface SignalRMessage {
  name: string;
  body: {
    action: SignalRAction;
    resource: ModelBase;
    version: string;
  };
  version: number | undefined;
}

function SignalRListener() {
  const queryClient = useQueryClient();
  const updateCommand = useUpdateCommand();
  const connection = useRef<HubConnection | null>(null);

  const handleStartFail = useRef((error: unknown) => {
    console.error('[signalR] failed to connect');
    console.error(error);

    setAppValue({
      isConnected: false,
      isReconnecting: false,
      isDisconnected: false,
      isRestarting: false,
    });
  });

  const handleStart = useRef(() => {
    console.debug('[signalR] connected');

    setAppValue({
      isConnected: true,
      isReconnecting: false,
      isDisconnected: false,
      isRestarting: false,
    });
  });

  const handleReconnecting = useRef(() => {
    setAppValue({ isReconnecting: true });
  });

  const handleReconnected = useRef(() => {
    setAppValue({
      isConnected: true,
      isReconnecting: false,
      isDisconnected: false,
      isRestarting: false,
    });

    // Repopulate the page (if a repopulator is set) to ensure things
    // are in sync after reconnecting.
    queryClient.invalidateQueries({ queryKey: ['/series'] });
    queryClient.invalidateQueries({ queryKey: ['/command'] });
    invalidatePlugins(queryClient);

    repopulatePage();
  });

  const handleClose = useRef(() => {
    console.debug('[signalR] connection closed');
  });

  const handleReceiveMessage = useRef((message: SignalRMessage) => {
    console.debug(
      `[signalR] received ${message.name}${
        message.version ? ` v${message.version}` : ''
      }`,
      message.body
    );

    const { name, body, version = 0 } = message;

    if (name === 'version') {
      setVersion({ version: body.version });
      return;
    }

    if (version < 1) {
      return;
    }

    if (name === 'calendar') {
      if (body.action === 'updated') {
        const updatedItem = body.resource as Work;
        updateQueryClientItem(queryClient, ['/calendar'], updatedItem, true);

        return;
      }
    }

    if (name === 'command') {
      if (body.action === 'sync') {
        queryClient.invalidateQueries({ queryKey: ['/command'] });
        return;
      }

      const resource = body.resource as Command;

      updateCommand(resource);

      invalidatePluginsOnCommand(queryClient, resource);

      return;
    }

    if (name === 'downloadclient') {
      const updatedItem = body.resource as DownloadClientModel;

      if (body.action === 'created' || body.action === 'updated') {
        updateQueryClientItem(
          queryClient,
          ['/downloadclient'],
          updatedItem,
          true
        );
      } else if (body.action === 'deleted') {
        removeQueryClientItem(
          queryClient,
          ['/downloadclient'],
          body.resource.id
        );
      }

      return;
    }

    if (name === 'work') {
      if (body.action === 'updated') {
        const updatedItem = body.resource as Work;

        updateQueryClientItem(
          queryClient,
          ['/work'],
          updatedItem,
          false,
          isSameWorkLink
        );
      }

      return;
    }

    if (name === 'workfile') {
      if (body.action === 'updated') {
        const updatedItem = body.resource as WorkFile;

        updateQueryClientItem(queryClient, ['/workFile'], updatedItem, true);

        // Repopulate the page to handle recently imported file
        repopulatePage('workFileUpdated');
      } else if (body.action === 'deleted') {
        const id = body.resource.id;

        removeQueryClientItem(queryClient, ['/workFile'], id);
        repopulatePage('workFileDeleted');
      }

      return;
    }

    if (name === 'health') {
      queryClient.invalidateQueries({ queryKey: ['/health'] });
      return;
    }

    if (name === 'importlist') {
      const updatedItem = body.resource as ImportListModel;

      if (body.action === 'created' || body.action === 'updated') {
        updateQueryClientItem(queryClient, ['/importlist'], updatedItem, true);
      } else if (body.action === 'deleted') {
        removeQueryClientItem(queryClient, ['/importlist'], body.resource.id);
      }

      return;
    }

    if (name === 'indexer') {
      const updatedItem = body.resource as IndexerModel;

      if (body.action === 'created' || body.action === 'updated') {
        updateQueryClientItem(queryClient, ['/indexer'], updatedItem, true);
      } else if (body.action === 'deleted') {
        removeQueryClientItem(queryClient, ['/indexer'], body.resource.id);
      }

      return;
    }

    if (name === 'metadata') {
      const updatedItem = body.resource as MetadataModel;

      if (body.action === 'updated') {
        updateQueryClientItem(queryClient, ['/metadata'], updatedItem, false);
      }

      return;
    }

    if (name === 'connection') {
      const updatedItem = body.resource as NotificationModel;

      if (body.action === 'created' || body.action === 'updated') {
        updateQueryClientItem(
          queryClient,
          ['/connection'],
          updatedItem,
          body.action === 'created'
        );
      } else if (body.action === 'deleted') {
        removeQueryClientItem(queryClient, ['/connection'], body.resource.id);
      }

      return;
    }

    if (name === 'pluginsource') {
      invalidatePlugins(queryClient);
      return;
    }

    if (name === 'qualitydefinition') {
      queryClient.invalidateQueries({ queryKey: ['/qualitydefinition'] });
      return;
    }

    if (name === 'queue') {
      throttledRefreshQueue();
      return;
    }

    if (name === 'queue/details') {
      queryClient.invalidateQueries({ queryKey: ['/queue/details'] });
      return;
    }

    if (name === 'queue/status') {
      const statusDetails = queryClient.getQueriesData({
        queryKey: ['/queue/status'],
      });

      statusDetails.forEach(([queryKey]) => {
        queryClient.setQueryData(queryKey, () => body.resource);
      });

      return;
    }

    if (name === 'rootfolder') {
      queryClient.invalidateQueries({ queryKey: ['/rootFolder'] });

      return;
    }

    if (name === 'series') {
      if (body.action === 'updated') {
        const updatedItem = body.resource as Series;

        updateQueryClientItem(queryClient, ['/series'], updatedItem, true);

        repopulatePage('seriesUpdated');
      } else if (body.action === 'deleted') {
        removeQueryClientItem(queryClient, ['/series'], body.resource.id);
      }

      return;
    }

    if (name === 'system/task') {
      queryClient.invalidateQueries({ queryKey: ['/system/task'] });
      return;
    }

    if (name === 'tag') {
      if (body.action !== 'sync') {
        return;
      }

      queryClient.invalidateQueries({ queryKey: ['/tag'] });
      queryClient.invalidateQueries({ queryKey: ['/tag/detail'] });

      return;
    }

    if (name === 'wanted/cutoff') {
      if (body.action !== 'updated') {
        return;
      }

      updatePagedItem<Work>(
        queryClient,
        ['/wanted/cutoff'],
        body.resource as Work,
        isSameWorkLink
      );

      return;
    }

    if (name === 'wanted/missing') {
      if (body.action !== 'updated') {
        return;
      }

      updatePagedItem<Work>(
        queryClient,
        ['/wanted/missing'],
        body.resource as Work,
        isSameWorkLink
      );

      return;
    }

    console.error(`signalR: Unable to find handler for ${name}`);
  });

  useEffect(() => {
    console.log('[signalR] starting');

    const url = `${window.Ocularr.urlBase}/signalr/messages`;

    connection.current = new HubConnectionBuilder()
      .configureLogging(new SignalRLogger(LogLevel.Information))
      .withUrl(
        `${url}?access_token=${encodeURIComponent(window.Ocularr.apiKey)}`
      )
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (retryContext) => {
          if (retryContext.elapsedMilliseconds > 180000) {
            setAppValue({ isDisconnected: true });
          }

          return Math.min(retryContext.previousRetryCount, 10) * 1000;
        },
      })
      .build();

    connection.current.onreconnecting(handleReconnecting.current);
    connection.current.onreconnected(handleReconnected.current);
    connection.current.onclose(handleClose.current);

    connection.current.on('receiveMessage', handleReceiveMessage.current);

    connection.current
      .start()
      .then(handleStart.current, handleStartFail.current);

    return () => {
      connection.current?.stop();
      connection.current = null;
    };
  }, []);

  return null;
}

export default SignalRListener;

const isSameWorkLink = (item: Work, updatedItem: Work) =>
  item.id === updatedItem.id && item.seriesId === updatedItem.seriesId;

const updatePagedItem = <T extends ModelBase>(
  queryClient: ReturnType<typeof useQueryClient>,
  queryKey: QueryKey,
  updatedItem: T,
  isSame: (item: T, updatedItem: T) => boolean = (item) =>
    item.id === updatedItem.id
) => {
  queryClient.setQueriesData(
    { queryKey },
    (oldData: PagedQueryResponse<T> | undefined) => {
      if (!oldData) {
        return oldData;
      }

      const itemIndex = oldData.records.findIndex((item) =>
        isSame(item, updatedItem)
      );

      if (itemIndex === -1) {
        return oldData;
      }

      return {
        ...oldData,
        records: oldData.records.map((item) => {
          if (isSame(item, updatedItem)) {
            return updatedItem;
          }

          return item;
        }),
      };
    }
  );
};

const updateQueryClientItem = <T extends ModelBase>(
  queryClient: ReturnType<typeof useQueryClient>,
  queryKey: QueryKey,
  updatedItem: T,
  addMissing: boolean,
  isSame: (item: T, updatedItem: T) => boolean = (item) =>
    item.id === updatedItem.id
) => {
  queryClient.setQueriesData({ queryKey }, (oldData: T[] | undefined) => {
    if (!oldData) {
      return oldData;
    }

    const itemIndex = oldData.findIndex((item) => isSame(item, updatedItem));

    if (itemIndex === -1 && addMissing) {
      return [...oldData, updatedItem];
    }

    return oldData.map((item) => {
      if (isSame(item, updatedItem)) {
        return updatedItem;
      }

      return item;
    });
  });
};

const removeQueryClientItem = <T extends ModelBase>(
  queryClient: ReturnType<typeof useQueryClient>,
  queryKey: QueryKey,
  id: T['id']
) => {
  queryClient.setQueriesData({ queryKey }, (oldData: T[] | undefined) => {
    if (!oldData) {
      return oldData;
    }

    const itemIndex = oldData.findIndex((item) => item.id === id);

    if (itemIndex === -1) {
      return oldData;
    }

    return oldData.filter((item) => item.id !== id);
  });
};
